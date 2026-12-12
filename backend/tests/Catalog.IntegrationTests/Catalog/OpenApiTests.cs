using System.Net;
using System.Text.Json;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Documentación publicada en cualquier entorno (R41F).</summary>
[Collection(PostgresCollection.Name)]
public class OpenApiTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    [Theory]
    [InlineData("post", "/categories", true, "201,400,401,409")]
    [InlineData("post", "/Category", true, "201,400,401,409")]
    [InlineData("get", "/categories", false, "200")]
    [InlineData("post", "/products", true, "201,400,401")]
    [InlineData("get", "/products/{id}", false, "200,400,404")]
    [InlineData("put", "/products/{id}", true, "200,400,401,404")]
    [InlineData("delete", "/products/{id}", true, "204,400,401,404")]
    [InlineData("get", "/health", false, "200,503")]
    [InlineData("post", "/auth/login", false, "200,400,401")]
    public async Task Document_lists_each_route_with_its_responses_and_token(
        string method,
        string path,
        bool requiresToken,
        string responses)
    {
        await using var factory = new ApiFactory(ConnectionString, "Production");
        using var client = factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/api/openapi/v1.json"));

        var operation = document.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method);
        Assert.Equal(
            responses.Split(','),
            operation.GetProperty("responses").EnumerateObject().Select(response => response.Name).Order());
        Assert.Equal(requiresToken, operation.TryGetProperty("security", out var security));
        if (requiresToken)
        {
            Assert.True(security[0].TryGetProperty("Bearer", out _));
        }
    }

    [Theory]
    [InlineData("/api/swagger/index.html")]
    [InlineData("/api/swagger/index.js")]
    public async Task Swagger_ui_is_public(string path)
    {
        await using var factory = new ApiFactory(ConnectionString, "Production");
        using var client = factory.CreateClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Document_keeps_the_api_prefix_so_swagger_can_call_the_routes()
    {
        using var client = Factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/api/openapi/v1.json"));

        var server = document.RootElement.GetProperty("servers")[0].GetProperty("url").GetString()!;
        Assert.EndsWith("/api", server.TrimEnd('/'), StringComparison.Ordinal);
    }
}
