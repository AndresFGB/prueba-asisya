using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Catalog.Application.Audit;
using Catalog.Application.BulkLoads;
using Catalog.Application.Categories;
using Catalog.Application.Options;
using Catalog.Application.Products;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Persistence;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Control de las cargas: criterios de R29F–R33F, R24NF, R45NF, R46NF y R73F.</summary>
[Collection(PostgresCollection.Name)]
public class BulkLoadControlTests(PostgresFixture fixture) : IAsyncLifetime
{
    private const string Loads = "/api/products/bulk-loads";

    private ApiFactory? _factory;
    private HttpClient _client = null!;
    private string _connectionString = string.Empty;

    public async Task InitializeAsync() => _connectionString = await fixture.CreateDatabaseAsync();

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }

    [Fact]
    public async Task Loads_are_listed_from_the_newest()
    {
        await StartAsync();
        var first = await RequestAsync(10);
        var second = await RequestAsync(20);

        var page = (await _client.GetFromJsonAsync<BulkLoadListResponse>(Loads))!;

        Assert.Equal([second.BulkLoadId, first.BulkLoadId], page.Items.Select(load => load.BulkLoadId));
        Assert.Equal((2, 100_000), (page.TotalCount, page.MaxProducts));
    }

    [Fact]
    public async Task One_invalid_row_out_of_ten_thousand_is_isolated()
    {
        await StartAsync(5_000, services => services.AddScoped<IProductGenerator>(_ =>
            new BadNamesGenerator(row => row == 7_342)));

        var load = await WaitAsync((await RequestAsync(10_000)).BulkLoadId);

        Assert.Equal(("Completada", 9_999, 1), (load.Status, load.Inserted, load.Failed));
        var error = Assert.Single(load.Errors);
        Assert.Equal((7_342, 2), (error.Position, error.BatchNumber));
        Assert.Equal(9_999L, await ScalarAsync("SELECT count(*) FROM \"Products\""));
    }

    [Fact]
    public async Task Errors_are_capped_but_every_failure_is_counted()
    {
        await StartAsync(500, services => services.AddScoped<IProductGenerator>(_ => new BadNamesGenerator(_ => true)));

        var load = await WaitAsync((await RequestAsync(1_200)).BulkLoadId);

        Assert.Equal(("Fallida", 0, 1_200, 0), (load.Status, load.Inserted, load.Failed, load.ConfirmedBatches));
        Assert.Equal(1_000, load.Errors.Count);
    }

    [Fact]
    public async Task Cancelling_midway_keeps_the_confirmed_batches()
    {
        var writer = new Script { PauseAfterBatch = 1 };
        await StartAsync(500, writer.Register);
        var id = (await RequestAsync(2_000)).BulkLoadId;
        await writer.Paused.Task.WaitAsync(TimeSpan.FromSeconds(30));

        await AssertStatusAsync(HttpStatusCode.Conflict, _client.DeleteAsync($"{Loads}/{id}?reason=prueba"));
        await AssertStatusAsync(HttpStatusCode.OK, _client.PostAsync($"{Loads}/{id}/cancel", null));
        writer.Release.SetResult();
        var load = await WaitAsync(id);

        Assert.Equal(("Cancelada", 1, 500), (load.Status, load.ConfirmedBatches, load.Inserted));
        Assert.Equal(500L, await ScalarAsync("SELECT count(*) FROM \"Products\""));
        await AssertStatusAsync(HttpStatusCode.Conflict, _client.PostAsync($"{Loads}/{id}/cancel", null));
        await AssertStatusAsync(HttpStatusCode.Conflict, _client.PostAsync($"{Loads}/{id}/retry", null));
        await AssertStatusAsync(HttpStatusCode.NotFound, _client.PostAsync($"{Loads}/999/cancel", null));
    }

    [Fact]
    public async Task Retrying_a_failed_batch_completes_the_load_without_duplicates()
    {
        var writer = new Script { FailBatch = 2 };
        await StartAsync(500, writer.Register);
        var id = (await RequestAsync(2_000)).BulkLoadId;

        var partial = await WaitAsync(id);
        Assert.Equal(("Parcial", 1_500, 500), (partial.Status, partial.Inserted, partial.Failed));
        Assert.Null(Assert.Single(partial.Errors).Field);

        await AssertStatusAsync(HttpStatusCode.Accepted, _client.PostAsync($"{Loads}/{id}/retry", null));
        var load = await WaitAsync(id);

        Assert.Equal(("Completada", 2_000, 0, 4), (load.Status, load.Inserted, load.Failed, load.ConfirmedBatches));
        Assert.Empty(load.Errors);
        Assert.Equal(2_000L, await ScalarAsync("SELECT count(DISTINCT \"LoadPosition\") FROM \"Products\""));
        await AssertStatusAsync(HttpStatusCode.Conflict, _client.PostAsync($"{Loads}/{id}/retry", null));
    }

    [Fact]
    public async Task An_interrupted_load_is_resumed_and_the_interruption_is_recorded()
    {
        var writer = new Script { CrashBatch = 5 };
        await StartAsync(5_000, writer.Register);
        var id = (await RequestAsync(25_000)).BulkLoadId;

        var load = await WaitAsync(id);

        Assert.Equal(("Completada", 25_000, 1), (load.Status, load.Inserted, load.ResumeCount));
        Assert.Equal(25_000L, await ScalarAsync("SELECT count(*) FROM \"Products\""));
        var resumed = Assert.Single(await AuditAsync("Reanudar"));
        Assert.Equal(
            "lote 5, filas 20.001 a 25.000",
            resumed.NewValues!.Value.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Undoing_deletes_the_products_and_discontinues_the_sold_ones()
    {
        await StartAsync();
        var id = (await RequestAsync(100)).BulkLoadId;
        await WaitAsync(id);
        await ExecuteAsync(
            """
            WITH sale AS (INSERT INTO "Orders" ("Status", "OrderDate") VALUES ('Pendiente', now()) RETURNING "OrderId")
            INSERT INTO "OrderDetails" ("OrderId", "ProductId", "UnitPrice", "Quantity", "Discount")
            SELECT sale."OrderId", product."ProductId", 1, 1, 0
            FROM sale, (SELECT "ProductId" FROM "Products" ORDER BY "ProductId" LIMIT 3) AS product
            """);

        await AssertStatusAsync(HttpStatusCode.BadRequest, _client.DeleteAsync($"{Loads}/{id}"));
        var response = await _client.DeleteAsync($"{Loads}/{id}?reason=carga%20equivocada");
        var result = (await response.Content.ReadFromJsonAsync<BulkLoadUndoResponse>())!;

        Assert.Equal((97, 3, "Deshecha"), (result.Deleted, result.Discontinued, result.Load.Status));
        Assert.Equal(3L, await ScalarAsync("SELECT count(*) FROM \"Products\""));
        Assert.Equal(3L, await ScalarAsync("SELECT count(*) FROM \"Products\" WHERE \"Discontinued\""));
        Assert.Equal("carga equivocada", Assert.Single(await AuditAsync("Deshacer"), e => e.Result == "Éxito").Reason);
        await AssertStatusAsync(HttpStatusCode.Conflict, _client.DeleteAsync($"{Loads}/{id}?reason=otra"));
        await AssertStatusAsync(HttpStatusCode.NotFound, _client.DeleteAsync($"{Loads}/999?reason=otra"));
    }

    private async Task StartAsync(int batchSize = 500, Action<IServiceCollection>? configure = null)
    {
        _factory = new ApiFactory(_connectionString)
        {
            BulkLoadBatchSize = batchSize,
            ConfigureExtraServices = configure,
        };
        _client = _factory.CreateClient();
        var token = (await _factory.LoginAsync(_client)).AccessToken;
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        foreach (var name in new[] { "SERVIDORES", "CLOUD" })
        {
            (await _client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest { CategoryName = name }))
                .EnsureSuccessStatusCode();
        }
    }

    private async Task<BulkLoadResponse> RequestAsync(int count)
    {
        var response = await _client.PostAsJsonAsync($"{Loads}/generate", new { count });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!;
    }

    private async Task<BulkLoadResponse> WaitAsync(int id)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < TimeSpan.FromSeconds(120))
        {
            var load = (await _client.GetFromJsonAsync<BulkLoadResponse>($"{Loads}/{id}"))!;
            if (load.Status is not ("Pendiente" or "EnProceso"))
            {
                return load;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"La carga {id} no terminó.");
    }

    private static async Task AssertStatusAsync(HttpStatusCode expected, Task<HttpResponseMessage> request) =>
        Assert.Equal(expected, (await request).StatusCode);

    private async Task<IReadOnlyList<AuditResponse>> AuditAsync(string action) =>
        [.. (await _client.GetFromJsonAsync<PagedResponse<AuditResponse>>($"/api/audit?action={action}"))!.Items];

    private async Task<long> ScalarAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Genera nombres demasiado largos en las filas elegidas, contadas desde 1.</summary>
    private sealed class BadNamesGenerator(Func<int, bool> isBad) : IProductGenerator
    {
        private readonly ProductGenerator _inner = new();
        private int _rows;

        public IReadOnlyList<Product> Generate(
            int count,
            int bulkLoadId,
            BulkLoadCategories categories,
            IRandomSource random)
        {
            var products = _inner.Generate(count, bulkLoadId, categories, random);
            foreach (var product in products)
            {
                if (isBad(++_rows))
                {
                    product.ProductName = new string('x', 41);
                }
            }

            return products;
        }
    }

    /// <summary>Provoca en un lote concreto una pausa, un fallo o una interrupción, una sola vez.</summary>
    private sealed class Script
    {
        private int _done;

        public int PauseAfterBatch { get; init; }

        public int FailBatch { get; init; }

        public int CrashBatch { get; init; }

        public TaskCompletionSource Paused { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Register(IServiceCollection services)
        {
            // Sin esperar 30 s a que venza el arrendamiento de la réplica "caída".
            services.PostConfigure<BulkLoadOptions>(options => options.LeaseSeconds = 2);
            services.AddScoped<IBulkLoadWriter>(provider =>
                new Writer(new BulkLoadWriter(provider.GetRequiredService<CatalogDbContext>()), this));
        }

        private sealed class Writer(IBulkLoadWriter inner, Script script) : IBulkLoadWriter
        {
            public Task<bool?> RenewLeaseAsync(int bulkLoadId, string owner, DateTime leaseUntil, CancellationToken ct) =>
                inner.RenewLeaseAsync(bulkLoadId, owner, leaseUntil, ct);

            public async Task WriteBatchAsync(
                BulkBatch batch,
                IReadOnlyList<Product> products,
                IReadOnlyList<BulkLoadError> rejected,
                CancellationToken ct)
            {
                if (batch.Number == script.FailBatch && Interlocked.Exchange(ref script._done, 1) == 0)
                {
                    throw new InvalidOperationException("Fallo forzado.");
                }

                // Como si el proceso muriera: ni se escribe el lote ni se toca la carga.
                if (batch.Number == script.CrashBatch && Interlocked.Exchange(ref script._done, 1) == 0)
                {
                    throw new OperationCanceledException("Caída forzada.");
                }

                await inner.WriteBatchAsync(batch, products, rejected, ct);

                if (batch.Number == script.PauseAfterBatch)
                {
                    script.Paused.TrySetResult();
                    await script.Release.Task.WaitAsync(ct);
                }
            }

            public Task FailBatchAsync(BulkBatch batch, string code, string message, CancellationToken ct) =>
                inner.FailBatchAsync(batch, code, message, ct);

            public Task FinishAsync(int bulkLoadId, string owner, DateTime nowUtc, CancellationToken ct) =>
                inner.FinishAsync(bulkLoadId, owner, nowUtc, ct);
        }
    }
}
