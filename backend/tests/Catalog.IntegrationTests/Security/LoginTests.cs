using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Catalog.Api.Authentication;
using Catalog.Application.Auth;
using Catalog.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Catalog.IntegrationTests.Security;

/// <summary>Inicio de sesión y administrador sembrado (R01F, R06I, R09NF).</summary>
[Collection(PostgresCollection.Name)]
public class LoginTests(PostgresFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public async Task Valid_credentials_return_a_token_that_the_api_accepts()
    {
        using var client = Factory.CreateClient();

        var login = await Factory.LoginAsync(client);

        var minutes = (login.ExpiresAt - DateTimeOffset.UtcNow).TotalMinutes;
        Assert.InRange(minutes, 59, 60);
        Assert.Equal("Bearer", login.TokenType);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        var response = await client.PostAsync("/api/probe", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, Factory.Probe.Writes);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_user_get_the_same_401_without_token()
    {
        using var client = Factory.CreateClient();
        var titles = new List<string?>();

        foreach (var (userName, password) in new[] { ("admin", "incorrecta-123"), ("nadie", Factory.Password) })
        {
            var response = await client.PostAsJsonAsync(
                "/api/auth/login",
                new LoginRequest { UserName = userName, Password = password });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(body.TryGetProperty("accessToken", out _));
            titles.Add(body.GetProperty("title").GetString());
        }

        Assert.Equal(titles[0], titles[1]);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"userName":"admin"}""")]
    [InlineData("""{"userName":"","password":"x"}""")]
    [InlineData("""{"userName":"123456789012345678901234567890123456789012345678901","password":"x"}""")]
    [InlineData("""no es json""")]
    public async Task Invalid_request_gets_400_problem_details(string json)
    {
        using var client = Factory.CreateClient();
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/auth/login", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public void Decoy_hash_is_shared_by_all_requests()
    {
        using var first = Factory.Services.CreateScope();
        using var second = Factory.Services.CreateScope();

        Assert.Same(
            first.ServiceProvider.GetRequiredService<DecoyPasswordHash>(),
            second.ServiceProvider.GetRequiredService<DecoyPasswordHash>());
    }

    [Fact]
    public async Task Admin_is_seeded_once_and_only_its_hash_is_stored()
    {
        using (var client = Factory.CreateClient())
        {
            await Factory.LoginAsync(client);
        }

        // Segundo arranque con otra contraseña: no crea otro usuario ni cambia el existente.
        await using var second = new ApiFactory(ConnectionString);
        using var secondClient = second.CreateClient();

        await using var context = PostgresFixture.CreateDbContext(ConnectionString);
        var user = Assert.Single(await context.Users.ToListAsync());
        Assert.Equal("admin", user.UserName);
        var hasher = new IdentityPasswordHasher();
        Assert.True(hasher.Verify(user.PasswordHash, Factory.Password));
        Assert.False(hasher.Verify(user.PasswordHash, TestSecrets.NewSecret()));
        Assert.DoesNotContain(Factory.Password, user.PasswordHash, StringComparison.Ordinal);

        var response = await secondClient.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { UserName = "admin", Password = Factory.Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
