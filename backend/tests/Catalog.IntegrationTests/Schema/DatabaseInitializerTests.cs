using Catalog.Api.Authentication;
using Catalog.Api.Database;
using Catalog.Application.Auth;
using Catalog.Application.Options;
using Catalog.Infrastructure;
using Catalog.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Catalog.IntegrationTests.Schema;

/// <summary>Inicialización del servicio <c>migrate</c> (R15NF).</summary>
[Collection(PostgresCollection.Name)]
public class DatabaseInitializerTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Creates_schema_and_a_single_administrator_on_an_empty_database()
    {
        var connectionString = await CreateEmptyDatabaseAsync();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Catalog"] = connectionString })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddScoped<AdminSeeder>();
        services.Configure<AdminOptions>(options =>
        {
            options.UserName = "admin";
            options.Password = TestSecrets.NewSecret();
        });
        await using var provider = services.BuildServiceProvider();

        await DatabaseInitializer.RunAsync(provider);
        await DatabaseInitializer.RunAsync(provider);

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(1, await context.Users.CountAsync());
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
    }

    private async Task<string> CreateEmptyDatabaseAsync()
    {
        var name = $"init_{Guid.NewGuid():N}";
        await using var connection = await fixture.OpenConnectionAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
        await command.ExecuteNonQueryAsync();

        return new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { Database = name }.ConnectionString;
    }
}
