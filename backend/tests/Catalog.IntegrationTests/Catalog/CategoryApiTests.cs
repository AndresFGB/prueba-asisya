using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Categories;
using Catalog.Application.Products;
using Catalog.IntegrationTests.Infrastructure;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Categorías por la API (R02F, R03F, R37F–R40F).</summary>
[Collection(PostgresCollection.Name)]
public class CategoryApiTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    [Theory]
    [InlineData("/api/categories")]
    [InlineData("/api/Category")]
    public async Task Both_routes_create_the_category_and_reject_a_repeated_name(string route)
    {
        using var client = await CreateAdminClientAsync();
        var request = new CreateCategoryRequest
        {
            CategoryName = "SERVIDORES",
            Description = "Equipos",
            Picture = "/img/categorias/servidores.webp",
        };

        var created = await client.PostAsJsonAsync(route, request);
        var repeated = await client.PostAsJsonAsync(route, request);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var category = (await created.Content.ReadFromJsonAsync<CategoryResponse>())!;
        Assert.True(category.CategoryId > 0);
        Assert.Equal(
            ("SERVIDORES", "Equipos", "/img/categorias/servidores.webp"),
            (category.CategoryName, category.Description, category.Picture));
        AssertProblem(HttpStatusCode.Conflict, repeated);
    }

    [Fact]
    public async Task List_is_public_and_returns_the_created_categories()
    {
        using var admin = await CreateAdminClientAsync();
        await CreateCategoryAsync(admin, "SERVIDORES");
        await CreateCategoryAsync(admin, "CLOUD");
        using var anonymous = Factory.CreateClient();

        var categories = await anonymous.GetFromJsonAsync<List<CategoryResponse>>("/api/categories");

        Assert.Equal(["CLOUD", "SERVIDORES"], categories!.Select(category => category.CategoryName));
        Assert.All(categories!, category => Assert.Equal($"/img/{category.CategoryName}.webp", category.Picture));
    }

    [Theory]
    [InlineData("/api/categories")]
    [InlineData("/api/Category")]
    public async Task Creating_without_token_answers_401(string route)
    {
        using var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(route, new CreateCategoryRequest { CategoryName = "CLOUD" });

        AssertProblem(HttpStatusCode.Unauthorized, response);
        Assert.Empty((await client.GetFromJsonAsync<List<CategoryResponse>>("/api/categories"))!);
    }

    [Fact]
    public async Task Update_applies_once_and_rejects_repeated_names_old_versions_and_unknown_ids()
    {
        using var admin = await CreateAdminClientAsync();
        await CreateCategoryAsync(admin, "CLOUD");
        var category = await CreateCategoryAsync(admin, "REDES");
        var url = $"/api/categories/{category.CategoryId}";

        AssertProblem(HttpStatusCode.Conflict, await admin.PutAsJsonAsync(url, Update("CLOUD", category.Version)));
        var updated = await admin.PutAsJsonAsync(url, Update("RED", category.Version));
        var stale = await admin.PutAsJsonAsync(url, Update("OTRA", category.Version));

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        AssertProblem(HttpStatusCode.Conflict, stale);
        Assert.Contains("urn:catalog:stale-data", await stale.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        var names = (await admin.GetFromJsonAsync<List<CategoryResponse>>("/api/categories"))!
            .Select(found => found.CategoryName);
        Assert.Equal(["CLOUD", "RED"], names);
        AssertProblem(HttpStatusCode.NotFound, await admin.PutAsJsonAsync("/api/categories/999", Update("X", 1)));
        AssertProblem(
            HttpStatusCode.BadRequest,
            await admin.PutAsJsonAsync(url, new CreateCategoryRequest { CategoryName = "SIN VERSION" }));
    }

    [Fact]
    public async Task Delete_requires_a_reason_and_keeps_a_category_with_products()
    {
        using var admin = await CreateAdminClientAsync();
        using var anonymous = Factory.CreateClient();
        var used = await CreateCategoryAsync(admin, "CLOUD");
        var empty = await CreateCategoryAsync(admin, "REDES");
        (await admin.PostAsJsonAsync(
            "/api/products",
            new ProductRequest { ProductName = "VM", CategoryId = used.CategoryId })).EnsureSuccessStatusCode();
        var url = $"/api/categories/{empty.CategoryId}";

        AssertProblem(HttpStatusCode.Unauthorized, await anonymous.DeleteAsync($"{url}?reason=sobra"));
        AssertProblem(HttpStatusCode.BadRequest, await admin.DeleteAsync(url));
        AssertProblem(
            HttpStatusCode.Conflict,
            await admin.DeleteAsync($"/api/categories/{used.CategoryId}?reason=sobra"));
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{url}?reason=sobra")).StatusCode);
        AssertProblem(HttpStatusCode.NotFound, await admin.DeleteAsync($"{url}?reason=sobra"));

        var left = (await anonymous.GetFromJsonAsync<List<CategoryResponse>>("/api/categories"))!;
        Assert.Equal("CLOUD", Assert.Single(left).CategoryName);
    }

    private static UpdateCategoryRequest Update(string name, uint version) =>
        new() { CategoryName = name, Version = version };
}
