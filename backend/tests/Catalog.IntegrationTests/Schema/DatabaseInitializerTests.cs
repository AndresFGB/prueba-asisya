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
    [Theory]
    [InlineData(false, 0, 0)]
    [InlineData(true, 3, 2)]
    public async Task Creates_schema_one_administrator_and_sample_data_only_when_asked(
        bool seedSampleData,
        int customers,
        int suppliers)
    {
        var connectionString = await CreateEmptyDatabaseAsync();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Catalog"] = connectionString,
                ["Database:SeedSampleData"] = seedSampleData.ToString(),
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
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
        Assert.Equal(customers, await context.Customers.CountAsync());
        Assert.Equal(suppliers, await context.Suppliers.CountAsync());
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
