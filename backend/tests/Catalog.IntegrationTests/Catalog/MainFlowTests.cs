using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Catalog.Application.Categories;
using Catalog.Application.Products;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Flujo principal completo contra un PostgreSQL desechable (R16NF).</summary>
[Collection(PostgresCollection.Name)]
public class MainFlowTests(PostgresFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public async Task Admin_logs_in_creates_a_category_and_a_product_and_reads_it_back()
    {
        using var admin = Factory.CreateClient();
        var login = await Factory.LoginAsync(admin);
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var categoryResponse = await admin.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryRequest { CategoryName = "SERVIDORES", Picture = "/img/categorias/servidores.webp" });
        Assert.Equal(HttpStatusCode.Created, categoryResponse.StatusCode);
        var category = (await categoryResponse.Content.ReadFromJsonAsync<CategoryResponse>())!;

        var productResponse = await admin.PostAsJsonAsync(
            "/api/products",
            new ProductRequest
            {
                ProductName = "Servidor rack 2U 64 GB",
                CategoryId = category.CategoryId,
                UnitPrice = 1250.50m,
                UnitsInStock = 7,
            });
        Assert.Equal(HttpStatusCode.Created, productResponse.StatusCode);
        var created = (await productResponse.Content.ReadFromJsonAsync<ProductResponse>())!;

        using var visitor = Factory.CreateClient();
        var readResponse = await visitor.GetAsync(productResponse.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, readResponse.StatusCode);
        var read = (await readResponse.Content.ReadFromJsonAsync<ProductResponse>())!;

        Assert.Equal(created.ProductId, read.ProductId);
        Assert.Equal("Servidor rack 2U 64 GB", read.ProductName);
        Assert.Equal(1250.50m, read.UnitPrice);
        Assert.Equal((short)7, read.UnitsInStock);
        Assert.Equal(category.CategoryId, read.CategoryId);
        Assert.Equal("SERVIDORES", read.CategoryName);
        Assert.Equal("/img/categorias/servidores.webp", read.CategoryPicture);
    }
}
