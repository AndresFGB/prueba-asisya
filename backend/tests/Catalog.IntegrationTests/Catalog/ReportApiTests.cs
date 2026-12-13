using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Customers;
using Catalog.Application.Reports;
using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Criterios de R69F y R70F frente a la suma calculada directamente en la base.</summary>
[Collection(PostgresCollection.Name)]
public class ReportApiTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    /// <summary>
    /// Productos 1 (categoría 1, proveedor 1) y 2 (categoría 2). Órdenes: una de cada estado para el
    /// primer vendedor en diciembre y una despachada del segundo en enero.
    /// </summary>
    private const string SalesSql = """
        INSERT INTO "Categories" ("CategoryName") VALUES ('SERVIDORES'), ('CLOUD');
        INSERT INTO "Suppliers" ("CompanyName") VALUES ('Proveedor');
        INSERT INTO "Products" ("ProductName", "CategoryId", "SupplierId")
            VALUES ('Uno', 1, 1), ('Dos', 2, NULL);
        INSERT INTO "Orders" ("CustomerId", "EmployeeId", "OrderDate", "Status")
            VALUES (1, 2, '2026-12-01T00:00:00Z', 'Pendiente'),
                   (1, 2, '2026-12-13T23:59:59Z', 'Despachada'),
                   (1, 2, '2026-12-05T00:00:00Z', 'Cancelada'),
                   (1, 3, '2026-01-10T00:00:00Z', 'Despachada');
        INSERT INTO "OrderDetails" ("OrderId", "ProductId", "UnitPrice", "Quantity", "Discount")
            VALUES (1, 1, 10, 2, 0.1), (1, 2, 5, 1, 0), (2, 2, 5, 4, 0),
                   (3, 1, 10, 100, 0), (4, 1, 10, 9, 0);
        """;

    [Fact]
    public async Task Top_products_match_the_database_and_leave_cancelled_orders_out()
    {
        using var client = await ShopAsync();

        var all = await TopAsync(client, string.Empty);

        Assert.Equal([(1, 11L), (2, 5L)], all);
        Assert.Equal([(1, 11L)], await TopAsync(client, "?top=1"));
        Assert.Equal([(2, 5L), (1, 2L)], await TopAsync(client, "?from=2026-12-01&to=2026-12-13"));
        Assert.Equal([(2, 5L)], await TopAsync(client, "?categoryId=2"));
        Assert.Equal([(1, 11L)], await TopAsync(client, "?supplierId=1"));
    }

    [Fact]
    public async Task Sales_by_employee_add_up_the_orders_that_are_not_cancelled()
    {
        using var client = await ShopAsync();

        var all = await SalesAsync(client, string.Empty);
        var december = await SalesAsync(client, "?from=2026-12-01&to=2026-12-13");

        Assert.Equal([(3, 1, 90m), (2, 2, 43m)], all);
        Assert.Equal([(2, 2, 43m)], december);
    }

    [Theory]
    [InlineData("top-products?top=0")]
    [InlineData("top-products?top=101")]
    [InlineData("top-products?from=2026-12-02&to=2026-12-01")]
    [InlineData("sales-by-employee?from=2026-12-02&to=2026-12-01")]
    [InlineData("sales-by-employee?from=ayer")]
    public async Task Invalid_filters_answer_400(string path)
    {
        using var client = await CreateAdminClientAsync();

        AssertProblem(HttpStatusCode.BadRequest, await client.GetAsync($"/api/reports/{path}"));
    }

    [Theory]
    [InlineData("top-products")]
    [InlineData("sales-by-employee")]
    public async Task Reports_require_a_token(string report)
    {
        using var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/reports/{report}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpClient> ShopAsync()
    {
        var client = await CreateAdminClientAsync();
        (await client.PostAsJsonAsync("/api/customers", new CustomerRequest { CompanyName = "Andes Tec" }))
            .EnsureSuccessStatusCode();

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(SalesSql, connection);
        await command.ExecuteNonQueryAsync();

        return client;
    }

    private static async Task<(int, long)[]> TopAsync(HttpClient client, string query) =>
        [
            .. (await client.GetFromJsonAsync<List<TopProductResponse>>($"/api/reports/top-products{query}"))!
                .Select(product => (product.ProductId, product.UnitsSold)),
        ];

    private static async Task<(int, int, decimal)[]> SalesAsync(HttpClient client, string query) =>
        [
            .. (await client.GetFromJsonAsync<List<EmployeeSalesResponse>>($"/api/reports/sales-by-employee{query}"))!
                .Select(sales => (sales.EmployeeId, sales.OrderCount, sales.Total)),
        ];
}
