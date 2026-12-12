using System.Net;
using Catalog.Infrastructure.Persistence;
using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Estado de salud (R42F).</summary>
[Collection(PostgresCollection.Name)]
public class HealthTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    private readonly PostgresFixture _fixture = fixture;

    [Fact]
    public async Task Health_answers_200_and_503_after_the_database_disappears()
    {
        using var client = Factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/health")).StatusCode);

        await DropDatabaseAsync();
        var response = await client.GetAsync("/api/health");

        AssertProblem(HttpStatusCode.ServiceUnavailable, response);
        Assert.DoesNotContain("Password", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_unreachable_server_is_reported_without_throwing()
    {
        await using var context = PostgresFixture.CreateDbContext(
            "Host=127.0.0.1;Port=1;Database=x;Username=x;Timeout=2");

        Assert.False(await new DatabaseStatus(context).IsReachableAsync(CancellationToken.None));
    }

    private async Task DropDatabaseAsync()
    {
        var name = new NpgsqlConnectionStringBuilder(ConnectionString).Database;
        await using var connection = await _fixture.OpenConnectionAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }
}
