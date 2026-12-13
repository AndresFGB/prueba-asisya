using System.Net;
using System.Net.Http.Json;
using Catalog.Application.BulkLoads;
using Catalog.Application.Customers;
using Catalog.Application.Products;
using Catalog.Infrastructure.Persistence;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;
using Npgsql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>El usuario restringido opera toda la API y no puede alterar la auditoría (R28NF).</summary>
[Collection(PostgresCollection.Name)]
public class AuditRoleTests(PostgresFixture fixture) : IAsyncLifetime
{
    private string _appConnection = string.Empty;

    public async Task InitializeAsync()
    {
        var owner = await fixture.CreateDatabaseAsync();
        var user = $"app_{Guid.NewGuid():N}";
        var password = TestSecrets.NewSecret();

        await using var context = PostgresFixture.CreateDbContext(owner);
        // Dos veces: migrate lo repite en cada arranque.
        await AppDatabaseRole.EnsureAsync(context, user, password);
        await AppDatabaseRole.EnsureAsync(context, user, password);

        _appConnection = new NpgsqlConnectionStringBuilder(owner) { Username = user, Password = password }
            .ConnectionString;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData("UPDATE \"AuditLogs\" SET \"Result\" = 'x'")]
    [InlineData("DELETE FROM \"AuditLogs\"")]
    [InlineData("TRUNCATE \"AuditLogs\"")]
    public async Task The_application_user_cannot_alter_the_audit(string sql)
    {
        await using var connection = new NpgsqlConnection(_appConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    [Fact]
    public async Task The_api_works_with_the_application_user()
    {
        await using var factory = new ApiFactory(_appConnection);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", (await factory.LoginAsync(client)).AccessToken);
        foreach (var name in new[] { "SERVIDORES", "CLOUD" })
        {
            (await client.PostAsJsonAsync("/api/categories", new { categoryName = name })).EnsureSuccessStatusCode();
        }

        (await client.PostAsJsonAsync("/api/customers", new CustomerRequest { CompanyName = "Andes Tec" }))
            .EnsureSuccessStatusCode();

        Assert.Equal("Completada", await LoadAsync(client, "products", 100));
        Assert.Equal("Completada", await LoadAsync(client, "orders", 20));
        var created = await client.PostAsJsonAsync("/api/products", new ProductRequest { ProductName = "VM", CategoryId = 1 });
        created.EnsureSuccessStatusCode();
        var location = created.Headers.Location!;
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{location}?reason=prueba")).StatusCode);
    }

    private static async Task<string> LoadAsync(HttpClient client, string kind, int count)
    {
        var response = await client.PostAsJsonAsync($"/api/{kind}/bulk-loads/generate", new { count });
        response.EnsureSuccessStatusCode();
        var id = (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!.BulkLoadId;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        while (true)
        {
            var load = await client.GetFromJsonAsync<BulkLoadResponse>($"/api/products/bulk-loads/{id}", timeout.Token);
            if (load!.Status is "Completada" or "Fallida")
            {
                return load.Status;
            }

            await Task.Delay(100, timeout.Token);
        }
    }
}
