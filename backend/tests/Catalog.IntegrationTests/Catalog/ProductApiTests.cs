using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Products;
using Catalog.IntegrationTests.Infrastructure;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Ciclo de vida de un producto por la API (R04F, R11F–R13F).</summary>
[Collection(PostgresCollection.Name)]
public class ProductApiTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    [Fact]
    public async Task A_product_is_created_read_updated_and_deleted()
    {
        using var admin = await CreateAdminClientAsync();
        using var anonymous = Factory.CreateClient();
        var servers = await CreateCategoryAsync(admin, "SERVIDORES");
        var cloud = await CreateCategoryAsync(admin, "CLOUD");

        var created = await admin.PostAsJsonAsync(
            "/api/products",
            new ProductRequest { ProductName = "Rack 1U", CategoryId = servers.CategoryId });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var product = (await created.Content.ReadFromJsonAsync<ProductResponse>())!;
        var location = created.Headers.Location!;
        Assert.EndsWith($"/api/products/{product.ProductId}", location.AbsolutePath, StringComparison.OrdinalIgnoreCase);

        var read = (await anonymous.GetFromJsonAsync<ProductResponse>(location))!;
        Assert.Equal(("Rack 1U", "SERVIDORES"), (read.ProductName, read.CategoryName));
        Assert.Equal("/img/SERVIDORES.webp", read.CategoryPicture);
        Assert.Equal(0m, read.UnitPrice);
        Assert.Equal((short)0, read.UnitsInStock);
        Assert.False(read.Discontinued);

        var updated = await admin.PutAsJsonAsync(
            location,
            new UpdateProductRequest
            {
                Version = read.Version,
                ProductName = "VM pequeña",
                CategoryId = cloud.CategoryId,
                QuantityPerUnit = "1 mes",
                UnitPrice = 12.34m,
                UnitsInStock = 7,
                Discontinued = true,
            });

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var after = (await anonymous.GetFromJsonAsync<ProductResponse>(location))!;
        Assert.Equal(("VM pequeña", "CLOUD", "1 mes"), (after.ProductName, after.CategoryName, after.QuantityPerUnit));
        Assert.Equal(12.34m, after.UnitPrice);
        Assert.Equal((short)7, after.UnitsInStock);
        Assert.True(after.Discontinued);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{location}?reason=prueba")).StatusCode);
        AssertProblem(HttpStatusCode.NotFound, await anonymous.GetAsync(location));
        AssertProblem(HttpStatusCode.NotFound, await admin.DeleteAsync($"{location}?reason=prueba"));
    }

    [Fact]
    public async Task Unknown_product_or_category_is_reported()
    {
        using var admin = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(admin, "CLOUD");
        var valid = new ProductRequest { ProductName = "VM", CategoryId = category.CategoryId };
        var unknownCategory = new ProductRequest { ProductName = "Otro", CategoryId = 999 };

        AssertProblem(
            HttpStatusCode.NotFound,
            await admin.PutAsJsonAsync("/api/products/999", Update("VM", category.CategoryId, 1)));
        var rejected = await admin.PostAsJsonAsync("/api/products", unknownCategory);
        AssertProblem(HttpStatusCode.BadRequest, rejected);
        Assert.Contains("CategoryId", await rejected.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var created = await admin.PostAsJsonAsync("/api/products", valid);
        var location = created.Headers.Location!;
        var version = (await created.Content.ReadFromJsonAsync<ProductResponse>())!.Version;
        AssertProblem(
            HttpStatusCode.BadRequest,
            await admin.PutAsJsonAsync(location, Update("Otro", 999, version)));
        Assert.Equal("VM", (await admin.GetFromJsonAsync<ProductResponse>(location))!.ProductName);
    }

    [Fact]
    public async Task Only_the_first_of_two_updates_with_the_same_version_is_applied()
    {
        using var admin = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(admin, "CLOUD");
        var created = await admin.PostAsJsonAsync(
            "/api/products",
            new ProductRequest { ProductName = "VM", CategoryId = category.CategoryId });
        var location = created.Headers.Location!;
        var version = (await created.Content.ReadFromJsonAsync<ProductResponse>())!.Version;

        var first = await admin.PutAsJsonAsync(location, Update("Primera", category.CategoryId, version));
        var second = await admin.PutAsJsonAsync(location, Update("Segunda", category.CategoryId, version));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.NotEqual(version, (await first.Content.ReadFromJsonAsync<ProductResponse>())!.Version);
        AssertProblem(HttpStatusCode.Conflict, second);
        Assert.Contains("urn:catalog:stale-data", await second.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal("Primera", (await admin.GetFromJsonAsync<ProductResponse>(location))!.ProductName);

        var withoutVersion = await admin.PutAsJsonAsync(
            location,
            new ProductRequest { ProductName = "Sin versión", CategoryId = category.CategoryId });
        AssertProblem(HttpStatusCode.BadRequest, withoutVersion);
    }

    [Fact]
    public async Task Writing_without_token_answers_401_and_changes_nothing()
    {
        using var admin = await CreateAdminClientAsync();
        using var anonymous = Factory.CreateClient();
        var category = await CreateCategoryAsync(admin, "CLOUD");
        var request = new ProductRequest { ProductName = "VM", CategoryId = category.CategoryId };
        var location = (await admin.PostAsJsonAsync("/api/products", request)).Headers.Location!;
        var change = new ProductRequest { ProductName = "Otro", CategoryId = category.CategoryId };

        AssertProblem(HttpStatusCode.Unauthorized, await anonymous.PostAsJsonAsync("/api/products", change));
        AssertProblem(HttpStatusCode.Unauthorized, await anonymous.PutAsJsonAsync(location, change));
        AssertProblem(HttpStatusCode.Unauthorized, await anonymous.DeleteAsync(location));

        Assert.Equal("VM", (await anonymous.GetFromJsonAsync<ProductResponse>(location))!.ProductName);
    }

    private static UpdateProductRequest Update(string name, int categoryId, uint version) =>
        new() { ProductName = name, CategoryId = categoryId, Version = version };
}
