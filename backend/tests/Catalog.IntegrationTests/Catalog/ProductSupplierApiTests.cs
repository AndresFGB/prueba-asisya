using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Products;
using Catalog.Application.Suppliers;
using Catalog.IntegrationTests.Infrastructure;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Proveedor del producto y filtro por proveedor (R57F, R58F).</summary>
[Collection(PostgresCollection.Name)]
public class ProductSupplierApiTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    [Fact]
    public async Task Product_keeps_an_existing_supplier_and_is_empty_without_one()
    {
        using var client = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(client, "CLOUD");
        var supplier = await CreateSupplierAsync(client, "Andes Tec");

        var created = await CreateProductAsync(client, category.CategoryId, supplier);

        var found = await GetAsync(client, created.ProductId);
        Assert.Equal((supplier, "Andes Tec"), (found.SupplierId, found.SupplierName));
        Assert.Equal("Andes Tec", created.SupplierName);
        Assert.Null((await CreateProductAsync(client, category.CategoryId, null)).SupplierId);
    }

    [Fact]
    public async Task Update_assigns_and_clears_the_supplier()
    {
        using var client = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(client, "CLOUD");
        var supplier = await CreateSupplierAsync(client, "Andes Tec");
        var created = await CreateProductAsync(client, category.CategoryId, null);

        foreach (var expected in new int?[] { supplier, null })
        {
            var response = await client.PutAsJsonAsync(
                $"/api/products/{created.ProductId}",
                await UpdateRequestAsync(client, created.ProductId, Request(category.CategoryId, expected)));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(expected, (await GetAsync(client, created.ProductId)).SupplierId);
        }
    }

    [Fact]
    public async Task Unknown_supplier_answers_400_and_changes_nothing()
    {
        using var client = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(client, "CLOUD");
        var created = await CreateProductAsync(client, category.CategoryId, null);

        var post = await client.PostAsJsonAsync("/api/products", Request(category.CategoryId, 999));
        var put = await client.PutAsJsonAsync(
            $"/api/products/{created.ProductId}",
            await UpdateRequestAsync(client, created.ProductId, Request(category.CategoryId, 999)));

        AssertProblem(HttpStatusCode.BadRequest, post);
        AssertProblem(HttpStatusCode.BadRequest, put);
        Assert.Contains("SupplierId", await post.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        var page = await client.GetFromJsonAsync<PagedResponse<ProductResponse>>("/api/products");
        Assert.Null(Assert.Single(page!.Items).SupplierId);
    }

    [Fact]
    public async Task Filter_returns_only_the_products_of_the_supplier()
    {
        using var client = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(client, "CLOUD");
        var first = await CreateSupplierAsync(client, "Uno");
        var second = await CreateSupplierAsync(client, "Dos");
        foreach (var supplier in new int?[] { first, first, second, null })
        {
            await CreateProductAsync(client, category.CategoryId, supplier);
        }

        var page = await client.GetFromJsonAsync<PagedResponse<ProductResponse>>($"/api/products?supplierId={first}");

        Assert.Equal(2, page!.TotalCount);
        Assert.All(page.Items, product => Assert.Equal(first, product.SupplierId));
    }

    private static ProductRequest Request(int categoryId, int? supplierId) =>
        new() { ProductName = "Servidor", CategoryId = categoryId, SupplierId = supplierId };

    /// <summary>El PUT exige la versión vigente (R39F).</summary>
    private static async Task<UpdateProductRequest> UpdateRequestAsync(
        HttpClient client,
        int productId,
        ProductRequest data) =>
        new()
        {
            ProductName = data.ProductName,
            CategoryId = data.CategoryId,
            SupplierId = data.SupplierId,
            Version = (await GetAsync(client, productId)).Version,
        };

    private static async Task<int> CreateSupplierAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/suppliers", new SupplierRequest { CompanyName = name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SupplierResponse>())!.SupplierId;
    }

    private static async Task<ProductResponse> CreateProductAsync(HttpClient client, int categoryId, int? supplierId)
    {
        var response = await client.PostAsJsonAsync("/api/products", Request(categoryId, supplierId));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProductResponse>())!;
    }

    private static async Task<ProductResponse> GetAsync(HttpClient client, int productId) =>
        (await client.GetFromJsonAsync<ProductResponse>($"/api/products/{productId}"))!;
}
