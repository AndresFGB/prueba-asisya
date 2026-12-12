using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Schema;

[Collection(PostgresCollection.Name)]
public class MigrationSmokeTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Initial_migration_is_applied_to_an_empty_database()
    {
        await using var connection = await fixture.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT \"MigrationId\" FROM \"__EFMigrationsHistory\"", connection);

        var migrations = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            migrations.Add(reader.GetString(0));
        }

        Assert.Contains(migrations, id => id.EndsWith("_InitialCreate", StringComparison.Ordinal));
    }
}
