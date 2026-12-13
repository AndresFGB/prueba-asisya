using System.Net;
using System.Net.Http.Json;
using System.Text;
using Catalog.Application.Customers;
using Catalog.Application.Employees;
using Catalog.Application.Orders;
using Catalog.Application.Products;
using Catalog.Application.Shippers;
using Catalog.IntegrationTests.Infrastructure;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Criterios de R64F–R68F, R72F, R42NF, R43NF y R16I.</summary>
[Collection(PostgresCollection.Name)]
public class OrderApiTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    [Fact]
    public async Task Valid_order_lowers_the_stock_and_totals_its_lines()
    {
        var shop = await OpenShopAsync();
        var first = await shop.ProductAsync(price: 100m, stock: 10);
        var second = await shop.ProductAsync(price: 2.5m, stock: 4);
        // Calienta la caché del detalle: la venta debe invalidarla.
        Assert.Equal((short)10, await shop.StockAsync(first));

        var response = await shop.OrderAsync(Line(first, 3, 0.1m), Line(second, 4));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = (await response.Content.ReadFromJsonAsync<OrderResponse>())!;
        Assert.Equal(280m, order.Total);
        Assert.Equal("Pendiente", order.Status);
        Assert.Equal("Andes Tec", order.CustomerName);
        Assert.NotNull(order.EmployeeName);
        Assert.Equal((short)7, await shop.StockAsync(first));
        Assert.Equal((short)0, await shop.StockAsync(second));
        Assert.Equal(280m, (await shop.GetAsync(order.OrderId)).Total);
    }

    [Theory]
    [InlineData(5, false)]
    [InlineData(1, true)]
    public async Task Failure_in_the_last_of_three_lines_saves_nothing(int quantity, bool discontinued)
    {
        var shop = await OpenShopAsync();
        var first = await shop.ProductAsync(price: 1m, stock: 10);
        var second = await shop.ProductAsync(price: 1m, stock: 10);
        var last = await shop.ProductAsync(price: 1m, stock: 2, discontinued);

        var response = await shop.OrderAsync(Line(first, 1), Line(second, 1), Line(last, quantity));

        AssertProblem(HttpStatusCode.Conflict, response);
        Assert.Equal((short)10, await shop.StockAsync(first));
        Assert.Equal((short)10, await shop.StockAsync(second));
        Assert.Equal((short)2, await shop.StockAsync(last));
        Assert.Equal(0, (await shop.ListAsync(string.Empty)).TotalCount);
    }

    [Fact]
    public async Task Twenty_simultaneous_orders_for_the_last_unit_sell_it_once()
    {
        var shop = await OpenShopAsync();
        var product = await shop.ProductAsync(price: 1m, stock: 1);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => shop.OrderAsync(Line(product, 1))));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(19, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal((short)0, await shop.StockAsync(product));
        Assert.Equal(1, (await shop.ListAsync(string.Empty)).TotalCount);
    }

    [Fact]
    public async Task Price_change_does_not_alter_previous_orders()
    {
        var shop = await OpenShopAsync();
        var product = await shop.ProductAsync(price: 10m, stock: 5);
        var order = await shop.PlaceAsync(Line(product, 2));

        await shop.UpdateProductAsync(product, price: 999m, stock: 3);

        Assert.Equal(20m, (await shop.GetAsync(order.OrderId)).Total);
    }

    [Theory]
    [InlineData("""{"employeeId":1,"lines":[{"productId":1,"quantity":1}]}""")]
    [InlineData("""{"customerId":1,"lines":[{"productId":1,"quantity":1}]}""")]
    [InlineData("""{"customerId":1,"employeeId":1,"lines":[]}""")]
    [InlineData("""{"customerId":1,"employeeId":1,"lines":[null]}""")]
    [InlineData("""{"customerId":1,"employeeId":1,"lines":[{"productId":1,"quantity":0}]}""")]
    [InlineData("""{"customerId":1,"employeeId":1,"lines":[{"productId":1,"quantity":1,"discount":1.5}]}""")]
    [InlineData("""{"customerId":1,"employeeId":1,"lines":[{"productId":1,"quantity":1},{"productId":1,"quantity":1}]}""")]
    [InlineData("""{"customerId":999,"employeeId":1,"lines":[{"productId":1,"quantity":1}]}""")]
    [InlineData("""{"customerId":1,"employeeId":999,"lines":[{"productId":1,"quantity":1}]}""")]
    [InlineData("""{"customerId":1,"employeeId":1,"lines":[{"productId":999,"quantity":1}]}""")]
    public async Task Invalid_order_answers_400_and_saves_nothing(string body)
    {
        var shop = await OpenShopAsync();
        var product = await shop.ProductAsync(price: 1m, stock: 5);
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        var response = await shop.Client.PostAsync("/api/orders", content);

        AssertProblem(HttpStatusCode.BadRequest, response);
        Assert.Equal((short)5, await shop.StockAsync(product));
        Assert.Equal(0, (await shop.ListAsync(string.Empty)).TotalCount);
    }

    [Fact]
    public async Task List_filters_by_seller_status_and_date_range()
    {
        var shop = await OpenShopAsync();
        var product = await shop.ProductAsync(price: 1m, stock: 10);
        var mine = await shop.PlaceAsync(Line(product, 1));
        await shop.PlaceAsync(Line(product, 1), shop.Sellers[1]);
        var today = DateOnly.FromDateTime(mine.OrderDate);
        var month = $"from={today.AddDays(1 - today.Day):yyyy-MM-dd}&to={today:yyyy-MM-dd}";

        var page = await shop.ListAsync($"?employeeId={shop.Sellers[0]}&{month}&status=Pendiente");

        Assert.Equal(mine.OrderId, Assert.Single(page.Items).OrderId);
        Assert.Equal(2, (await shop.ListAsync($"?customerId={shop.CustomerId}")).TotalCount);
        Assert.Equal(0, (await shop.ListAsync($"?to={today.AddDays(-1):yyyy-MM-dd}")).TotalCount);
        Assert.Equal(0, (await shop.ListAsync("?status=Cancelada")).TotalCount);
        AssertProblem(HttpStatusCode.BadRequest, await shop.Client.GetAsync("/api/orders?status=1"));
    }

    [Fact]
    public async Task Ship_assigns_shipper_and_date_and_closes_the_order()
    {
        var shop = await OpenShopAsync();
        var product = await shop.ProductAsync(price: 1m, stock: 5);
        var order = await shop.PlaceAsync(Line(product, 2));

        var response = await shop.ShipAsync(order.OrderId, shop.ShipperId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var shipped = await shop.GetAsync(order.OrderId);
        Assert.Equal("Despachada", shipped.Status);
        Assert.Equal(shop.ShipperId, shipped.ShipperId);
        Assert.NotNull(shipped.ShipperName);
        Assert.NotNull(shipped.ShippedDate);
        AssertProblem(HttpStatusCode.Conflict, await shop.ShipAsync(order.OrderId, shop.ShipperId));
        AssertProblem(HttpStatusCode.Conflict, await shop.CancelAsync(order.OrderId));
        Assert.Equal((short)3, await shop.StockAsync(product));
    }

    [Fact]
    public async Task Cancel_returns_the_stock_and_closes_the_order()
    {
        var shop = await OpenShopAsync();
        var product = await shop.ProductAsync(price: 1m, stock: 5);
        var order = await shop.PlaceAsync(Line(product, 2));
        Assert.Equal((short)3, await shop.StockAsync(product));

        var response = await shop.CancelAsync(order.OrderId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Cancelada", (await shop.GetAsync(order.OrderId)).Status);
        Assert.Equal((short)5, await shop.StockAsync(product));
        AssertProblem(HttpStatusCode.Conflict, await shop.CancelAsync(order.OrderId));
        AssertProblem(HttpStatusCode.Conflict, await shop.ShipAsync(order.OrderId, shop.ShipperId));
        Assert.Equal((short)5, await shop.StockAsync(product));
    }

    [Fact]
    public async Task Cancel_that_would_overflow_the_stock_changes_nothing()
    {
        var shop = await OpenShopAsync();
        var product = await shop.ProductAsync(price: 1m, stock: 5);
        var order = await shop.PlaceAsync(Line(product, 2));
        await shop.UpdateProductAsync(product, price: 1m, stock: short.MaxValue);

        AssertProblem(HttpStatusCode.Conflict, await shop.CancelAsync(order.OrderId));

        Assert.Equal("Pendiente", (await shop.GetAsync(order.OrderId)).Status);
        Assert.Equal(short.MaxValue, await shop.StockAsync(product));
    }

    [Fact]
    public async Task Unknown_order_answers_404()
    {
        var shop = await OpenShopAsync();

        AssertProblem(HttpStatusCode.NotFound, await shop.Client.GetAsync("/api/orders/999"));
        AssertProblem(HttpStatusCode.NotFound, await shop.ShipAsync(999, shop.ShipperId));
        AssertProblem(HttpStatusCode.NotFound, await shop.CancelAsync(999));
    }

    [Fact]
    public async Task Product_with_sales_cannot_be_deleted()
    {
        var shop = await OpenShopAsync();
        var product = await shop.ProductAsync(price: 1m, stock: 5);
        var order = await shop.PlaceAsync(Line(product, 1));

        var response = await shop.Client.DeleteAsync($"/api/products/{product}?reason=prueba");

        AssertProblem(HttpStatusCode.Conflict, response);
        Assert.Contains("descontinuado", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal((short)4, await shop.StockAsync(product));
        Assert.Single((await shop.GetAsync(order.OrderId)).Lines);
    }

    [Fact]
    public async Task Without_token_answers_401()
    {
        using var client = Factory.CreateClient();

        AssertProblem(HttpStatusCode.Unauthorized, await client.GetAsync("/api/orders"));
        AssertProblem(HttpStatusCode.Unauthorized, await client.PostAsync("/api/orders/1/cancel", null));
    }

    private static OrderLineRequest Line(int productId, int quantity, decimal? discount = null) =>
        new() { ProductId = productId, Quantity = (short)quantity, Discount = discount };

    private async Task<Shop> OpenShopAsync()
    {
        var client = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(client, "CLOUD");
        var customer = await client.PostAsJsonAsync("/api/customers", new CustomerRequest { CompanyName = "Andes Tec" });
        customer.EnsureSuccessStatusCode();
        var employees = (await client.GetFromJsonAsync<List<EmployeeResponse>>("/api/employees"))!;
        var shippers = (await client.GetFromJsonAsync<List<ShipperResponse>>("/api/shippers"))!;

        return new Shop(
            client,
            category.CategoryId,
            (await customer.Content.ReadFromJsonAsync<CustomerResponse>())!.CustomerId,
            [.. employees.Where(employee => employee.ReportsTo is not null).Select(employee => employee.EmployeeId)],
            shippers[0].ShipperId);
    }

    private sealed record Shop(HttpClient Client, int CategoryId, int CustomerId, int[] Sellers, int ShipperId)
    {
        public async Task<int> ProductAsync(decimal price, short stock, bool discontinued = false)
        {
            var response = await Client.PostAsJsonAsync("/api/products", Product(price, stock, discontinued));
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<ProductResponse>())!.ProductId;
        }

        public async Task UpdateProductAsync(int productId, decimal price, short stock)
        {
            var url = $"/api/products/{productId}";
            var version = (await Client.GetFromJsonAsync<ProductResponse>(url))!.Version;
            var change = new UpdateProductRequest
            {
                ProductName = "Servidor",
                CategoryId = CategoryId,
                UnitPrice = price,
                UnitsInStock = stock,
                Version = version,
            };
            (await Client.PutAsJsonAsync(url, change)).EnsureSuccessStatusCode();
        }

        public async Task<short?> StockAsync(int productId) =>
            (await Client.GetFromJsonAsync<ProductResponse>($"/api/products/{productId}"))!.UnitsInStock;

        public Task<HttpResponseMessage> OrderAsync(params OrderLineRequest[] lines) => SendAsync(Sellers[0], lines);

        public async Task<OrderResponse> PlaceAsync(OrderLineRequest line, int? sellerId = null)
        {
            var response = await SendAsync(sellerId ?? Sellers[0], [line]);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<OrderResponse>())!;
        }

        public async Task<OrderResponse> GetAsync(int orderId) =>
            (await Client.GetFromJsonAsync<OrderResponse>($"/api/orders/{orderId}"))!;

        public async Task<PagedResponse<OrderSummaryResponse>> ListAsync(string query) =>
            (await Client.GetFromJsonAsync<PagedResponse<OrderSummaryResponse>>($"/api/orders{query}"))!;

        public Task<HttpResponseMessage> ShipAsync(int orderId, int shipperId) =>
            Client.PostAsJsonAsync($"/api/orders/{orderId}/ship", new ShipOrderRequest { ShipperId = shipperId });

        public Task<HttpResponseMessage> CancelAsync(int orderId) =>
            Client.PostAsync($"/api/orders/{orderId}/cancel", null);

        private ProductRequest Product(decimal price, short stock, bool discontinued) => new()
        {
            ProductName = "Servidor",
            CategoryId = CategoryId,
            UnitPrice = price,
            UnitsInStock = stock,
            Discontinued = discontinued,
        };

        private Task<HttpResponseMessage> SendAsync(int sellerId, OrderLineRequest[] lines) =>
            Client.PostAsJsonAsync(
                "/api/orders",
                new CreateOrderRequest { CustomerId = CustomerId, EmployeeId = sellerId, Lines = [.. lines] });
    }
}
