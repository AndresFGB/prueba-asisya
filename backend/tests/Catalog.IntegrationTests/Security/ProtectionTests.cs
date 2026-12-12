using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Catalog.IntegrationTests.Infrastructure;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Catalog.IntegrationTests.Security;

/// <summary>Protección por defecto, CORS y datos sensibles (R05NF, R37NF, R30NF).</summary>
[Collection(PostgresCollection.Name)]
public class ProtectionTests(PostgresFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public async Task Without_token_a_new_endpoint_answers_401_and_does_not_run()
    {
        using var client = Factory.CreateClient();

        var response = await client.PostAsync("/api/probe", null);

        await AssertRejected(response);
    }

    [Fact]
    public async Task Tampered_token_is_rejected()
    {
        using var client = Factory.CreateClient();
        var parts = (await Factory.LoginAsync(client)).AccessToken.Split('.');
        var payload = Base64UrlEncoder.Decode(parts[1]).Replace("\"admin\"", "\"otro\"", StringComparison.Ordinal);

        var response = await PostWithToken(client, $"{parts[0]}.{Base64UrlEncoder.Encode(payload)}.{parts[2]}");

        await AssertRejected(response);
    }

    [Fact]
    public async Task Token_signed_with_another_key_is_rejected()
    {
        using var client = Factory.CreateClient();

        var response = await PostWithToken(client, Forge(TestSecrets.NewSecret(), DateTime.UtcNow.AddMinutes(30)));

        await AssertRejected(response);
    }

    [Fact]
    public async Task Expired_token_is_rejected()
    {
        using var client = Factory.CreateClient();

        var response = await PostWithToken(client, Forge(Factory.SigningKey, DateTime.UtcNow.AddSeconds(-5)));

        await AssertRejected(response);
    }

    [Fact]
    public async Task Forged_token_helper_is_accepted_when_current()
    {
        // Control: los rechazos anteriores se deben a la firma o la fecha, no a los demás datos.
        using var client = Factory.CreateClient();

        var response = await PostWithToken(client, Forge(Factory.SigningKey, DateTime.UtcNow.AddMinutes(30)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Api_documentation_is_public()
    {
        using var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(ApiFactory.SpaOrigin, true)]
    [InlineData("http://otro.pruebas.test", false)]
    public async Task Preflight_is_authorized_only_for_the_spa_origin(string origin, bool allowed)
    {
        using var client = Factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/probe");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
        if (allowed)
        {
            Assert.Equal(origin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        }
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Internal_error_answers_problem_details_without_the_exception_message(string environment)
    {
        await using var factory = new ApiFactory(ConnectionString, environment);
        factory.Probe.FailureMessage = $"Host=db;Password={TestSecrets.NewSecret()}";
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/probe/fail");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Password", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Logs_contain_no_password_token_or_connection_string()
    {
        using var client = Factory.CreateClient();
        const string wrongPassword = "clave-equivocada-de-prueba";
        using var failed = new StringContent(
            $$"""{"userName":"admin","password":"{{wrongPassword}}"}""",
            Encoding.UTF8,
            "application/json");
        await client.PostAsync("/api/auth/login", failed);

        var token = (await Factory.LoginAsync(client)).AccessToken;
        await PostWithToken(client, token);
        var badToken = Forge(TestSecrets.NewSecret(), DateTime.UtcNow.AddMinutes(30));
        await PostWithToken(client, badToken);

        var logs = string.Join(Environment.NewLine, Factory.Logs);
        Assert.NotEmpty(logs);
        foreach (var secret in new[]
        {
            Factory.Password, wrongPassword, token, badToken, Factory.SigningKey, ConnectionString, "Password=",
        })
        {
            Assert.DoesNotContain(secret, logs, StringComparison.Ordinal);
        }
    }

    private static string Forge(string key, DateTime expires) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "catalog-api",
            Audience = "catalog-spa",
            IssuedAt = expires.AddMinutes(-60),
            NotBefore = expires.AddMinutes(-60),
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha256),
        });

    private static async Task<HttpResponseMessage> PostWithToken(HttpClient client, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/probe");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    private async Task AssertRejected(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await response.Content.ReadAsStringAsync());
        Assert.Equal(0, Factory.Probe.Writes);
    }
}
