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
    [InlineData("put", "/categories/{id}", true, "200,400,401,404,409")]
    [InlineData("delete", "/categories/{id}", true, "204,400,401,404,409")]
    [InlineData("get", "/products", false, "200,400")]
    [InlineData("post", "/products", true, "201,400,401")]
    [InlineData("get", "/products/export", true, "200,400,401")]
    [InlineData("get", "/products/{id}", false, "200,400,404")]
    [InlineData("put", "/products/{id}", true, "200,400,401,404,409")]
    [InlineData("delete", "/products/{id}", true, "204,400,401,404,409")]
    [InlineData("post", "/suppliers", true, "201,400,401")]
    [InlineData("get", "/suppliers", true, "200,400,401")]
    [InlineData("put", "/suppliers/{id}", true, "200,400,401,404")]
    [InlineData("post", "/customers", true, "201,400,401")]
    [InlineData("get", "/customers", true, "200,400,401")]
    [InlineData("put", "/customers/{id}", true, "200,400,401,404")]
    [InlineData("get", "/employees", true, "200,401")]
    [InlineData("get", "/shippers", true, "200,401")]
    [InlineData("post", "/orders", true, "201,400,401,409")]
    [InlineData("get", "/orders", true, "200,400,401")]
    [InlineData("get", "/orders/{id}", true, "200,400,401,404")]
    [InlineData("post", "/orders/{id}/ship", true, "200,400,401,404,409")]
    [InlineData("post", "/orders/{id}/cancel", true, "200,400,401,404,409")]
    [InlineData("get", "/health", false, "200,503")]
    [InlineData("post", "/auth/login", false, "200,400,401")]
    [InlineData("post", "/products/bulk-loads/generate", true, "202,400,401,409")]
    [InlineData("post", "/Product", true, "202,400,401,409")]
    [InlineData("get", "/products/bulk-loads/{id}", true, "200,400,401,404")]
    [InlineData("get", "/products/bulk-loads", true, "200,400,401")]
    [InlineData("post", "/products/bulk-loads/{id}/cancel", true, "200,400,401,404,409")]
    [InlineData("post", "/products/bulk-loads/{id}/retry", true, "202,400,401,404,409")]
    [InlineData("delete", "/products/bulk-loads/{id}", true, "200,400,401,404,409")]
    [InlineData("post", "/products/bulk-loads/import", true, "202,400,401")]
    [InlineData("get", "/audit", true, "200,400,401")]
    [InlineData("post", "/orders/bulk-loads/generate", true, "202,400,401,409")]
    [InlineData("get", "/reports/top-products", true, "200,400,401")]
    [InlineData("get", "/reports/sales-by-employee", true, "200,400,401")]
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

    [Fact]
    public async Task Product_list_documents_the_contract_parameters_and_response()
    {
        using var client = Factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/api/openapi/v1.json"));

        var operation = document.RootElement.GetProperty("paths").GetProperty("/products").GetProperty("get");
        var parameters = operation.GetProperty("parameters").EnumerateArray()
            .ToDictionary(parameter => parameter.GetProperty("name").GetString()!);

        Assert.Equal(
            new[] { "categoryId", "maxPrice", "minPrice", "page", "pageSize", "search", "sortBy", "sortDirection", "supplierId" }
                .OrderBy(name => name, StringComparer.Ordinal),
            parameters.Keys.OrderBy(name => name, StringComparer.Ordinal));
        Assert.All(parameters.Values, parameter => Assert.Equal("query", parameter.GetProperty("in").GetString()));

        Assert.Equal(1, parameters["page"].GetProperty("schema").GetProperty("default").GetInt32());
        Assert.Equal(20, parameters["pageSize"].GetProperty("schema").GetProperty("default").GetInt32());
        Assert.Equal("asc", parameters["sortDirection"].GetProperty("schema").GetProperty("default").GetString());
        foreach (var optional in new[] { "categoryId", "supplierId", "minPrice", "maxPrice", "search", "sortBy" })
        {
            Assert.False(parameters[optional].GetProperty("schema").TryGetProperty("default", out _));
        }

        Assert.Equal("integer", TypeOf(parameters["page"]));
        Assert.Equal("integer", TypeOf(parameters["pageSize"]));
        Assert.Equal("integer", TypeOf(parameters["categoryId"]));
        Assert.Equal("integer", TypeOf(parameters["supplierId"]));
        Assert.Equal("number", TypeOf(parameters["minPrice"]));
        Assert.Equal("number", TypeOf(parameters["maxPrice"]));
        Assert.Equal("string", TypeOf(parameters["search"]));
        Assert.Equal("string", TypeOf(parameters["sortBy"]));
        Assert.Equal("string", TypeOf(parameters["sortDirection"]));

        var response = operation.GetProperty("responses").GetProperty("200")
            .GetProperty("content").GetProperty("application/json").GetProperty("schema");
        var reference = response.GetProperty("$ref").GetString()!;
        var schema = document.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty(reference[(reference.LastIndexOf('/') + 1)..]);

        Assert.Equal(
            new[] { "items", "page", "pageSize", "totalCount", "totalPages" }.OrderBy(name => name, StringComparer.Ordinal),
            schema.GetProperty("properties").EnumerateObject().Select(property => property.Name)
                .OrderBy(name => name, StringComparer.Ordinal));

        var itemReference = schema.GetProperty("properties").GetProperty("items")
            .GetProperty("items").GetProperty("$ref").GetString()!;
        Assert.EndsWith("/ProductResponse", itemReference, StringComparison.Ordinal);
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

    private static string TypeOf(JsonElement parameter)
    {
        var type = parameter.GetProperty("schema").GetProperty("type");
        return type.ValueKind == JsonValueKind.Array
            ? type.EnumerateArray().Select(value => value.GetString()!).First()
            : type.GetString()!;
    }
}
