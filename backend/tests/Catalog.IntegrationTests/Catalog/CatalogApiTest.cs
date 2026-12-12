using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Catalog.Application.Categories;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Base de las pruebas del catálogo: clientes con sesión y comprobación de errores.</summary>
public abstract class CatalogApiTest(PostgresFixture fixture) : ApiTest(fixture)
{
    protected async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = Factory.CreateClient();
        var token = (await Factory.LoginAsync(client)).AccessToken;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected static async Task<CategoryResponse> CreateCategoryAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryRequest { CategoryName = name, Picture = $"/img/{name}.webp" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CategoryResponse>())!;
    }

    protected static void AssertProblem(HttpStatusCode expected, HttpResponseMessage response)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
