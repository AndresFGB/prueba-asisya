using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Auth;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Caída del servidor de base de datos (R32NF): contenedor propio, porque se detiene.</summary>
public class DatabaseOutageTests
{
    [Fact]
    public async Task Listing_login_and_health_answer_503_while_the_server_is_down()
    {
        await using var container = new PostgreSqlBuilder(PostgresFixture.Image).Build();
        await container.StartAsync();
        await using (var context = PostgresFixture.CreateDbContext(container.GetConnectionString()))
        {
            await context.Database.MigrateAsync();
        }

        await using var factory = new ApiFactory(container.GetConnectionString());
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/products")).StatusCode);

        await container.StopAsync();

        AssertUnavailable(await client.GetAsync("/api/products"));
        AssertUnavailable(await client.GetAsync("/api/health"));
        AssertUnavailable(await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { UserName = factory.UserName, Password = factory.Password }));
    }

    private static void AssertUnavailable(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
