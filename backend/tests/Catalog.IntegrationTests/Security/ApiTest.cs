using Catalog.IntegrationTests.Infrastructure;

namespace Catalog.IntegrationTests.Security;

/// <summary>Base de las pruebas de la API: una base de datos migrada y vacía por prueba.</summary>
public abstract class ApiTest(PostgresFixture fixture) : IAsyncLifetime
{
    protected string ConnectionString { get; private set; } = string.Empty;

    protected ApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        ConnectionString = await fixture.CreateDatabaseAsync();
        Factory = new ApiFactory(ConnectionString);
    }

    public async Task DisposeAsync() => await Factory.DisposeAsync();
}
