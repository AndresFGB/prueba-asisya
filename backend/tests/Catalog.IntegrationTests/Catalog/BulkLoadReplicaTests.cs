using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Catalog.Application.BulkLoads;
using Catalog.Application.Categories;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;
using Npgsql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Tres réplicas comparten la cola sin repetir cargas (R26NF).</summary>
[Collection(PostgresCollection.Name)]
public class BulkLoadReplicaTests(PostgresFixture fixture) : IAsyncLifetime
{
    private const int BatchSize = 1_000;
    private const int Requested = 20_000;

    private static readonly string[] Replicas = ["replica-a", "replica-b", "replica-c"];

    private readonly List<ApiFactory> _factories = [];
    private readonly List<HttpClient> _clients = [];

    private HttpClient _client = null!;

    private string ConnectionString { get; set; } = string.Empty;

    public async Task InitializeAsync()
    {
        ConnectionString = await fixture.CreateDatabaseAsync();
        var password = TestSecrets.NewSecret();

        foreach (var replica in Replicas)
        {
            var factory = new ApiFactory(ConnectionString)
            {
                Password = password,
                ReplicaName = replica,
                BulkLoadBatchSize = BatchSize,
            };
            _factories.Add(factory);
            _clients.Add(factory.CreateClient());
        }

        _client = _clients[0];
        var token = (await _factories[0].LoginAsync(_client)).AccessToken;
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        await CreateCategoryAsync(_client, "SERVIDORES");
        await CreateCategoryAsync(_client, "CLOUD");
    }

    public async Task DisposeAsync()
    {
        foreach (var client in _clients)
        {
            client.Dispose();
        }

        foreach (var factory in _factories)
        {
            await factory.DisposeAsync();
        }
    }

    [Fact]
    public async Task Three_replicas_process_three_loads_of_twenty_thousand()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ =>
            _client.PostAsJsonAsync(
                "/api/products/bulk-loads/generate",
                new { count = Requested })));

        var loads = new List<BulkLoadResponse>();
        foreach (var response in responses)
        {
            response.EnsureSuccessStatusCode();
            loads.Add((await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!);
        }

        var finished = await Task.WhenAll(loads.Select(load =>
            WaitUntilFinishedAsync(load.BulkLoadId, TimeSpan.FromSeconds(180))));

        foreach (var load in finished)
        {
            Assert.Equal("Completada", load.Status);
            Assert.Equal(Requested, load.Inserted);
            Assert.Contains(load.ProcessedBy!, Replicas);
            Assert.Equal(Requested, await CountProductsAsync(load.BulkLoadId));
        }

        Assert.Equal(60_000, await CountAllProductsAsync());
    }

    private async Task<BulkLoadResponse> WaitUntilFinishedAsync(int id, TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < timeout)
        {
            var response = await _client.GetAsync($"/api/products/bulk-loads/{id}");
            response.EnsureSuccessStatusCode();
            var load = (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!;
            if (load.Status is "Completada" or "Fallida")
            {
                return load;
            }

            await Task.Delay(100);
        }

        Assert.Fail($"La carga {id} no terminó en {timeout}.");
        return null!;
    }

    private static async Task CreateCategoryAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryRequest { CategoryName = name, Picture = $"/img/{name}.webp" });
        response.EnsureSuccessStatusCode();
    }

    private async Task<int> CountProductsAsync(int bulkLoadId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT count(*) FROM \"Products\" WHERE \"BulkLoadId\" = @id",
            connection);
        command.Parameters.AddWithValue("id", bulkLoadId);

        return (int)(long)(await command.ExecuteScalarAsync())!;
    }

    private async Task<int> CountAllProductsAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT count(*) FROM \"Products\"", connection);

        return (int)(long)(await command.ExecuteScalarAsync())!;
    }
}
