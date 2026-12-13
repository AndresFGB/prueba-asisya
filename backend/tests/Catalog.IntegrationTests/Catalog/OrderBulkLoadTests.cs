using System.Net;
using System.Net.Http.Json;
using Catalog.Application.BulkLoads;
using Catalog.Application.Customers;
using Catalog.Application.Options;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Generación masiva de órdenes de punta a punta (R71F, R23NF, R43NF).</summary>
[Collection(PostgresCollection.Name)]
public class OrderBulkLoadTests(PostgresFixture fixture) : IAsyncLifetime
{
    private string _connectionString = string.Empty;
    private ApiFactory _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _connectionString = await fixture.CreateDatabaseAsync();
        _factory = new ApiFactory(_connectionString)
        {
            BulkLoadBatchSize = 200,
            // El tope se prueba con pocos registros.
            ConfigureExtraServices = services => services.PostConfigure<BulkLoadOptions>(
                options => options.MaxErrors = 50),
        };
        _client = _factory.CreateClient();
        _client.DefaultRequestHeaders.Authorization =
            new("Bearer", (await _factory.LoginAsync(_client)).AccessToken);
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task Thousand_orders_add_up_and_leave_no_negative_stock()
    {
        await AddCustomerAsync();
        // Existencias para una parte de las órdenes: las demás fallan y superan el tope.
        await ExecuteAsync(
            """
            INSERT INTO "Products" ("ProductName", "UnitPrice", "UnitsInStock")
            SELECT 'P' || n, 10, 200 FROM generate_series(1, 10) n
            """);

        var created = await RequestAsync(1_000);
        Assert.Equal("Ordenes", created.Target);
        var load = await WaitAsync(created.BulkLoadId);

        Assert.Equal("Completada", load.Status);
        Assert.Equal(1_000, load.Inserted + load.Failed);
        Assert.True(load.Inserted > 0);
        Assert.True(load.Failed > 50);
        Assert.Equal(50, load.Errors.Count);
        Assert.All(load.Errors, error =>
        {
            Assert.InRange(error.Position, 1, 1_000);
            Assert.Equal((error.Position - 1) / 200 + 1, error.BatchNumber);
            Assert.Equal(OrderAllocation.InsufficientStock, error.Code);
        });
        Assert.Equal(load.Inserted, await ScalarAsync("SELECT count(*) FROM \"Orders\""));
        Assert.Equal(0, await ScalarAsync("SELECT count(*) FROM \"Products\" WHERE \"UnitsInStock\" < 0"));
        // Lo que falta de existencias es exactamente lo vendido.
        Assert.Equal(
            2_000,
            await ScalarAsync(
                """
                SELECT (SELECT sum("UnitsInStock") FROM "Products")
                     + (SELECT sum("Quantity") FROM "OrderDetails")
                """));
    }

    [Fact]
    public async Task Request_without_customers_or_with_an_invalid_count_saves_nothing()
    {
        var missing = await _client.PostAsJsonAsync("/api/orders/bulk-loads/generate", new { count = 10 });
        Assert.Equal(HttpStatusCode.Conflict, missing.StatusCode);

        var invalid = await _client.PostAsJsonAsync("/api/orders/bulk-loads/generate", new { count = 0 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        Assert.Equal(0, await ScalarAsync("SELECT count(*) FROM \"BulkLoads\""));
    }

    private async Task AddCustomerAsync() =>
        (await _client.PostAsJsonAsync("/api/customers", new CustomerRequest { CompanyName = "Andes Tec" }))
            .EnsureSuccessStatusCode();

    private async Task<BulkLoadResponse> RequestAsync(int count)
    {
        var response = await _client.PostAsJsonAsync("/api/orders/bulk-loads/generate", new { count });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var load = (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!;
        Assert.EndsWith($"/api/products/bulk-loads/{load.BulkLoadId}", response.Headers.Location!.ToString());
        return load;
    }

    private async Task<BulkLoadResponse> WaitAsync(int id)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        while (true)
        {
            var load = await _client.GetFromJsonAsync<BulkLoadResponse>($"/api/products/bulk-loads/{id}", timeout.Token);
            if (load!.Status is "Completada" or "Fallida")
            {
                return load;
            }

            await Task.Delay(100, timeout.Token);
        }
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> ScalarAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }
}
