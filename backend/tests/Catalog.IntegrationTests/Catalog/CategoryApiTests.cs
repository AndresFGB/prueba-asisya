using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Categories;
using Catalog.IntegrationTests.Infrastructure;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Categorías por la API (R02F, R03F, R40F).</summary>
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
}
