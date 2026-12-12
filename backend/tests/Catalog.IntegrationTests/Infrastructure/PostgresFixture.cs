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
            _container = new PostgreSqlBuilder(Image).Build();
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

    public CatalogDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(ConnectionString).Options);

    public async Task<NpgsqlConnection> OpenConnectionAsync()
    {
        var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}
