using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Catalog.Application.BulkLoads;
using Catalog.Application.Categories;
using Catalog.Domain.Entities;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit.Abstractions;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>
/// Cargas de punta a punta con el proceso de fondo: estado, totales, rangos y monotonía
/// (R05F, R06F, R05I, R28F, R09I).
/// </summary>
[Collection(PostgresCollection.Name)]
public class BulkLoadProcessingTests(PostgresFixture fixture, ITestOutputHelper output) : IAsyncLifetime
{
    private const int ProcessingBatchSize = 500;

    private ApiFactory _factory = null!;
    private HttpClient _client = null!;
    private string _adminPassword = string.Empty;

    private string ConnectionString { get; set; } = string.Empty;

    private int ServersId { get; set; }

    private int CloudId { get; set; }

    public async Task InitializeAsync()
    {
        ConnectionString = await fixture.CreateDatabaseAsync();
        _factory = new ApiFactory(ConnectionString) { BulkLoadBatchSize = ProcessingBatchSize };
        _adminPassword = _factory.Password;
        _client = await CreateAdminClientAsync(_factory);
        ServersId = (await CreateCategoryAsync(_client, "SERVIDORES")).CategoryId;
        CloudId = (await CreateCategoryAsync(_client, "CLOUD")).CategoryId;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task Load_of_2001_finishes_completed_with_five_batches()
    {
        var created = await RequestAsync(2_001);

        var observed = await WaitUntilFinishedAsync(
            _client,
            created.BulkLoadId,
            TimeSpan.FromSeconds(60));
        var last = observed[^1];

        Assert.Equal("Completada", last.Status);
        Assert.Equal(5, last.ConfirmedBatches);
        Assert.Equal(5, last.TotalBatches);
        Assert.Equal(2_001, last.Inserted);
        Assert.Equal("test-replica", last.ProcessedBy);
        Assert.NotNull(last.StartedAt);
        Assert.NotNull(last.FinishedAt);
        Assert.True(last.StartedAt!.Value <= last.FinishedAt!.Value);
        Assert.Equal(2_001, await CountProductsAsync(created.BulkLoadId));
    }

    [Fact]
    public async Task Products_are_split_between_servers_and_cloud()
    {
        var created = await RequestAsync(2_001);

        await WaitUntilFinishedAsync(_client, created.BulkLoadId, TimeSpan.FromSeconds(60));

        var groups = await CategoryCountsAsync(created.BulkLoadId);
        Assert.Equal(2_001, groups.Sum(group => group.Count));
        Assert.Equal(0, groups.Where(group => group.CategoryId is null).Sum(group => group.Count));
        Assert.Contains(groups, group => group.CategoryId == ServersId);
        Assert.Contains(groups, group => group.CategoryId == CloudId);
    }

    [Fact]
    public async Task Prices_stocks_and_flags_stay_within_the_contract()
    {
        var created = await RequestAsync(2_001);

        await WaitUntilFinishedAsync(_client, created.BulkLoadId, TimeSpan.FromSeconds(60));

        var stats = await ReadStatsAsync(created.BulkLoadId);
        Assert.InRange(stats.MinPrice, 1m, 10_000m);
        Assert.InRange(stats.MaxPrice, 1m, 10_000m);
        Assert.Equal(0, stats.UnroundedPrices);
        Assert.InRange(stats.MinStock, (short)0, (short)1_000);
        Assert.InRange(stats.MaxStock, (short)0, (short)1_000);
        Assert.InRange(stats.MinOnOrder, (short)0, (short)100);
        Assert.InRange(stats.MaxOnOrder, (short)0, (short)100);
        Assert.InRange(stats.MinReorder, (short)0, (short)50);
        Assert.InRange(stats.MaxReorder, (short)0, (short)50);
        Assert.True(stats.Discontinued <= 200, $"Descontinuados: {stats.Discontinued}.");
    }

    [Fact]
    public async Task Names_come_from_the_templates_of_each_category()
    {
        var created = await RequestAsync(2_001);

        await WaitUntilFinishedAsync(_client, created.BulkLoadId, TimeSpan.FromSeconds(60));

        var serverNames = await ReadNamesAsync(created.BulkLoadId, ServersId);
        Assert.Equal(20, serverNames.Count);
        Assert.All(
            serverNames,
            name => Assert.True(
                name.StartsWith("Servidor", StringComparison.Ordinal)
                    || name.StartsWith("Switch", StringComparison.Ordinal)
                    || name.StartsWith("Almacenamiento NAS", StringComparison.Ordinal),
                name));

        var cloudNames = await ReadNamesAsync(created.BulkLoadId, CloudId);
        Assert.Equal(20, cloudNames.Count);
        Assert.All(
            cloudNames,
            name => Assert.True(
                name.StartsWith("Máquina virtual", StringComparison.Ordinal)
                    || name.StartsWith("Almacenamiento en la nube", StringComparison.Ordinal)
                    || name.StartsWith("Base de datos", StringComparison.Ordinal)
                    || name.StartsWith("Respaldo", StringComparison.Ordinal),
                name));
    }

    [Fact]
    public async Task Confirmed_batches_and_inserted_never_decrease()
    {
        var created = await RequestAsync(2_001);

        var observed = await WaitUntilFinishedAsync(
            _client,
            created.BulkLoadId,
            TimeSpan.FromSeconds(60));

        for (var i = 1; i < observed.Count; i++)
        {
            Assert.True(observed[i].ConfirmedBatches >= observed[i - 1].ConfirmedBatches);
            Assert.True(observed[i].Inserted >= observed[i - 1].Inserted);
        }
    }

    [Fact]
    public async Task Statuses_never_go_back_and_end_completed()
    {
        var created = await RequestAsync(2_001);

        var observed = await WaitUntilFinishedAsync(
            _client,
            created.BulkLoadId,
            TimeSpan.FromSeconds(60));

        var statuses = observed.Select(load => load.Status switch
        {
            "Pendiente" => 0,
            "EnProceso" => 1,
            "Completada" => 2,
            _ => 3,
        }).ToList();

        for (var i = 1; i < statuses.Count; i++)
        {
            Assert.True(statuses[i] >= statuses[i - 1]);
        }

        Assert.Equal(2, statuses[^1]);
    }

    [Fact]
    public async Task A_failure_on_the_third_batch_leaves_two_confirmed_batches()
    {
        await RestartFactoryAsync(
            ProcessingBatchSize,
            services => services.AddScoped<IProductGenerator>(provider =>
                new FailingOnThirdBatchGenerator(
                    new ProductGenerator(provider.GetRequiredService<IRandomSource>()))));

        var created = await RequestAsync(2_000);

        var observed = await WaitUntilFinishedAsync(
            _client,
            created.BulkLoadId,
            TimeSpan.FromSeconds(60));
        var last = observed[^1];

        Assert.Equal("Fallida", last.Status);
        Assert.Equal(2, last.ConfirmedBatches);
        Assert.Equal(1_000, last.Inserted);
        Assert.NotNull(last.FinishedAt);
        Assert.Equal(1_000, await CountProductsAsync(created.BulkLoadId));
    }

    [Fact]
    public async Task One_hundred_thousand_products_use_the_default_batch()
    {
        await RestartFactoryAsync(5_000);

        var stopwatch = Stopwatch.StartNew();
        var created = await RequestAsync(100_000);
        stopwatch.Stop();

        Assert.True(
            stopwatch.Elapsed < TimeSpan.FromSeconds(1),
            $"El 202 tardó {stopwatch.Elapsed}.");

        var observed = await WaitUntilFinishedAsync(
            _client,
            created.BulkLoadId,
            TimeSpan.FromSeconds(180));
        var last = observed[^1];

        Assert.Equal("Completada", last.Status);
        Assert.Equal(100_000, last.Inserted);
        Assert.Equal(20, last.ConfirmedBatches);
        Assert.Equal(100_000, await CountAllProductsAsync());
        Assert.NotNull(last.StartedAt);
        Assert.NotNull(last.FinishedAt);
        output.WriteLine($"Carga de 100.000: {last.FinishedAt - last.StartedAt}.");
    }

    private static async Task<IReadOnlyList<BulkLoadResponse>> WaitUntilFinishedAsync(
        HttpClient client,
        int id,
        TimeSpan timeout)
    {
        var observed = new List<BulkLoadResponse>();
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < timeout)
        {
            var response = await client.GetAsync($"/api/products/bulk-loads/{id}");
            response.EnsureSuccessStatusCode();
            var load = (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!;
            observed.Add(load);

            if (load.Status is "Completada" or "Fallida")
            {
                return observed;
            }

            await Task.Delay(100);
        }

        Assert.Fail($"La carga {id} no terminó en {timeout}.");
        return observed;
    }

    private async Task<BulkLoadResponse> RequestAsync(int count)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/products/bulk-loads/generate",
            new { count });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!;
    }

    private async Task RestartFactoryAsync(
        int batchSize,
        Action<IServiceCollection>? configureExtraServices = null)
    {
        _client.Dispose();
        await _factory.DisposeAsync();

        _factory = new ApiFactory(ConnectionString)
        {
            BulkLoadBatchSize = batchSize,
            Password = _adminPassword,
            ConfigureExtraServices = configureExtraServices,
        };
        _client = await CreateAdminClientAsync(_factory);
    }

    private static async Task<HttpClient> CreateAdminClientAsync(ApiFactory factory)
    {
        var client = factory.CreateClient();
        var token = (await factory.LoginAsync(client)).AccessToken;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<CategoryResponse> CreateCategoryAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryRequest { CategoryName = name, Picture = $"/img/{name}.webp" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CategoryResponse>())!;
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

    private async Task<IReadOnlyList<CategoryCount>> CategoryCountsAsync(int bulkLoadId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT "CategoryId", count(*)
            FROM "Products" WHERE "BulkLoadId" = @id
            GROUP BY "CategoryId"
            """,
            connection);
        command.Parameters.AddWithValue("id", bulkLoadId);

        var groups = new List<CategoryCount>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            groups.Add(new CategoryCount(
                reader.IsDBNull(0) ? null : reader.GetInt32(0),
                reader.GetInt64(1)));
        }

        return groups;
    }

    private async Task<IReadOnlyList<string>> ReadNamesAsync(int bulkLoadId, int categoryId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT "ProductName" FROM "Products"
            WHERE "BulkLoadId" = @id AND "CategoryId" = @category
            LIMIT 20
            """,
            connection);
        command.Parameters.AddWithValue("id", bulkLoadId);
        command.Parameters.AddWithValue("category", categoryId);

        var names = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    private async Task<ProductStats> ReadStatsAsync(int bulkLoadId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT min("UnitPrice"), max("UnitPrice"),
                   count(*) FILTER (WHERE "UnitPrice" <> round("UnitPrice", 2)),
                   min("UnitsInStock"), max("UnitsInStock"),
                   min("UnitsOnOrder"), max("UnitsOnOrder"),
                   min("ReorderLevel"), max("ReorderLevel"),
                   count(*) FILTER (WHERE "Discontinued")
            FROM "Products" WHERE "BulkLoadId" = @id
            """,
            connection);
        command.Parameters.AddWithValue("id", bulkLoadId);

        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return new ProductStats(
            reader.GetDecimal(0),
            reader.GetDecimal(1),
            reader.GetInt64(2),
            reader.GetInt16(3),
            reader.GetInt16(4),
            reader.GetInt16(5),
            reader.GetInt16(6),
            reader.GetInt16(7),
            reader.GetInt16(8),
            reader.GetInt64(9));
    }

    private sealed record CategoryCount(int? CategoryId, long Count);

    private sealed record ProductStats(
        decimal MinPrice,
        decimal MaxPrice,
        long UnroundedPrices,
        short MinStock,
        short MaxStock,
        short MinOnOrder,
        short MaxOnOrder,
        short MinReorder,
        short MaxReorder,
        long Discontinued);
}

/// <summary>Genera un nombre inválido en el tercer lote para probar la interrupción (R23NF).</summary>
internal sealed class FailingOnThirdBatchGenerator(ProductGenerator inner) : IProductGenerator
{
    private int _calls;

    public IReadOnlyList<Product> Generate(int count, int bulkLoadId, BulkLoadCategories categories)
    {
        var products = inner.Generate(count, bulkLoadId, categories);
        if (++_calls == 3)
        {
            products[0].ProductName = new string('x', 41);
        }

        return products;
    }
}
