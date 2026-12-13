using Catalog.Infrastructure.Persistence;
using DotNet.Testcontainers.Builders;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Catalog.IntegrationTests.Infrastructure;

/// <summary>
/// PostgreSQL real en un contenedor (AD-10; nunca el proveedor InMemory). Se levanta una vez
/// por colección y se le aplica la migración del repositorio. Requiere Docker Desktop encendido.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string Image = "postgres:18-alpine";

    private PostgreSqlContainer? _container;

    public string ConnectionString =>
        _container?.GetConnectionString()
        ?? throw new InvalidOperationException("El contenedor de PostgreSQL no se ha iniciado.");

    public async Task InitializeAsync()
    {
        try
        {
            // Cada prueba crea su base con su propio pool; los pools inactivos viven minutos y el
            // máximo por defecto (100) se agota con la suite completa.
            _container = new PostgreSqlBuilder(Image)
                .WithCommand("-c", "max_connections=500")
                .Build();
            await _container.StartAsync();
        }
        catch (DockerUnavailableException exception)
        {
            throw new InvalidOperationException(
                "Las pruebas de integración necesitan Docker Desktop encendido (Testcontainers). " +
                "Las pruebas unitarias corren sin Docker: dotnet test backend/tests/Catalog.UnitTests",
                exception);
        }

        await using var context = CreateDbContext();
        await context.Database.MigrateAsync();
    }

    public CatalogDbContext CreateDbContext() => CreateDbContext(ConnectionString);

    public static CatalogDbContext CreateDbContext(string connectionString) =>
        new(new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(connectionString).Options);

    public async Task<NpgsqlConnection> OpenConnectionAsync()
    {
        var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    /// <summary>Crea una base vacía y migrada, para pruebas que necesitan estado propio.</summary>
    public async Task<string> CreateDatabaseAsync()
    {
        var name = $"api_{Guid.NewGuid():N}";
        await using (var connection = await OpenConnectionAsync())
        await using (var command = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection))
        {
            await command.ExecuteNonQueryAsync();
        }

        var connectionString = new NpgsqlConnectionStringBuilder(ConnectionString) { Database = name }.ConnectionString;
        await using var context = CreateDbContext(connectionString);
        await context.Database.MigrateAsync();
        return connectionString;
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}
