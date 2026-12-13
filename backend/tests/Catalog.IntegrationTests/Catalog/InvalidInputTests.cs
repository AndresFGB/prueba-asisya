using System.Net;
using System.Text;
using Catalog.IntegrationTests.Infrastructure;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Batería de entradas mal formadas y valores límite: ningún 500 (R31NF, R38NF).</summary>
[Collection(PostgresCollection.Name)]
public class InvalidInputTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    private static readonly string[] Bodies =
    [
        "",
        "null",
        "{",
        "[]",
        "\"texto\"",
        """{"productName":123,"categoryId":1}""",
        """{"productName":"VM","categoryId":"uno"}""",
        """{"productName":"VM","categoryId":99999999999}""",
        """{"productName":"VM","categoryId":-1}""",
        """{"productName":"VM","categoryId":1,"unitPrice":1e400}""",
        """{"productName":"VM","categoryId":1,"unitPrice":100000000}""",
        """{"productName":"VM","categoryId":1,"unitsInStock":40000}""",
        """{"productName":"VM","categoryId":1,"discontinued":"si"}""",
        """{"productName":"V\u0000M","categoryId":1}""",
        """{"productName":"VM","categoryId":1,"quantityPerUnit":"\u0000"}""",
        """{"productName":"\ud800","categoryId":1}""",
    ];

    [Theory]
    [InlineData("POST", "/api/products")]
    [InlineData("PUT", "/api/products/1")]
    public async Task Malformed_or_out_of_range_bodies_answer_400(string method, string route)
    {
        using var client = await CreateAdminClientAsync();
        await CreateCategoryAsync(client, "CLOUD");
        // El producto 1 existe para que PUT llegue hasta la validación del cuerpo.
        (await SendAsync(client, "POST", "/api/products", """{"productName":"VM","categoryId":1}"""))
            .EnsureSuccessStatusCode();

        foreach (var body in Bodies.Append($$"""{"productName":"{{new string('a', 10_000)}}","categoryId":1}"""))
        {
            var response = await SendAsync(client, method, route, body);

            Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{body}: {response.StatusCode}");
            AssertProblem(HttpStatusCode.BadRequest, response);
        }
    }

    [Theory]
    [InlineData("""{"categoryName":"a\u0000"}""")]
    [InlineData("""{"categoryName":"CLOUD","description":"a\u0000"}""")]
    [InlineData("""{"categoryName":"CLOUD","picture":"ftp://x"}""")]
    [InlineData("""{"categoryName":null}""")]
    [InlineData("{")]
    public async Task Invalid_category_answers_400(string body)
    {
        using var client = await CreateAdminClientAsync();

        AssertProblem(HttpStatusCode.BadRequest, await SendAsync(client, "POST", "/api/categories", body));
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?page=-1")]
    [InlineData("?page=abc")]
    [InlineData("?pageSize=0")]
    [InlineData("?pageSize=-1")]
    [InlineData("?pageSize=abc")]
    [InlineData("?pageSize=101")]
    [InlineData("?minPrice=-1")]
    [InlineData("?maxPrice=-1")]
    [InlineData("?minPrice=abc")]
    [InlineData("?minPrice=500&maxPrice=100")]
    [InlineData("?search=aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("?search=a%00b")]
    [InlineData("?sortBy=id")]
    [InlineData("?sortBy=ProductName%3B%20DROP%20TABLE%20%22Products%22")]
    [InlineData("?sortDirection=up")]
    public async Task Invalid_list_parameters_answer_400(string query)
    {
        using var client = Factory.CreateClient();

        AssertProblem(HttpStatusCode.BadRequest, await client.GetAsync($"/api/products{query}"));
    }

    [Fact]
    public async Task Invalid_utf8_and_unsupported_content_types_are_client_errors()
    {
        using var client = await CreateAdminClientAsync();
        using var broken = new ByteArrayContent([.. "{\"categoryName\":\""u8, 0xC3, 0x28, .. "\"}"u8]);
        broken.Headers.ContentType = new("application/json");
        using var text = new StringContent("hola", Encoding.UTF8, "text/plain");
        using var charset = new ByteArrayContent("{}"u8.ToArray());
        charset.Headers.TryAddWithoutValidation("Content-Type", "application/json; charset=nada");

        AssertProblem(HttpStatusCode.BadRequest, await client.PostAsync("/api/categories", broken));
        AssertProblem(HttpStatusCode.UnsupportedMediaType, await client.PostAsync("/api/categories", text));
        AssertProblem(HttpStatusCode.UnsupportedMediaType, await client.PostAsync("/api/categories", charset));
    }

    [Theory]
    [InlineData("-1", HttpStatusCode.NotFound)]
    [InlineData("0", HttpStatusCode.NotFound)]
    [InlineData("abc", HttpStatusCode.BadRequest)]
    [InlineData("99999999999", HttpStatusCode.BadRequest)]
    public async Task Strange_identifiers_are_client_errors(string id, HttpStatusCode expected)
    {
        using var client = await CreateAdminClientAsync();

        AssertProblem(expected, await client.GetAsync($"/api/products/{id}"));
        AssertProblem(expected, await client.DeleteAsync($"/api/products/{id}?reason=prueba"));
    }

    [Fact]
    public async Task Login_with_a_null_character_answers_400()
    {
        using var client = Factory.CreateClient();

        var response = await SendAsync(
            client,
            "POST",
            "/api/auth/login",
            """{"userName":"a\u0000","password":"clave"}""");

        AssertProblem(HttpStatusCode.BadRequest, response);
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string method,
        string route,
        string body)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), route)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        return await client.SendAsync(request);
    }
}
