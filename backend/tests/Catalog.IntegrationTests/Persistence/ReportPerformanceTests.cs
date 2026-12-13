using System.Diagnostics;
using System.Net.Http.Json;
using Catalog.Application.BulkLoads;
using Catalog.Application.Customers;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;
using Npgsql;
using Xunit.Abstractions;

namespace Catalog.IntegrationTests.Persistence;

/// <summary>Reportes sobre 100.000 líneas generadas con la carga de órdenes (R44NF).</summary>
[Collection(PostgresCollection.Name)]
public class ReportPerformanceTests(PostgresFixture fixture, ITestOutputHelper output)
{
    private const int Queries = 20;

    [Fact]
    public async Task Each_report_answers_within_a_second_over_100_000_lines()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var factory = new ApiFactory(connectionString);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", (await factory.LoginAsync(client)).AccessToken);

        (await client.PostAsJsonAsync("/api/customers", new CustomerRequest { CompanyName = "Andes Tec" }))
            .EnsureSuccessStatusCode();
        await ScalarAsync(
            connectionString,
            """
            INSERT INTO "Products" ("ProductName", "UnitPrice", "UnitsInStock")
            SELECT 'P' || n, 10, 30000 FROM generate_series(1, 1000) n
            """);

        // Cada orden tiene 3 líneas en promedio: 36.000 órdenes pasan de 100.000.
        var response = await client.PostAsJsonAsync("/api/orders/bulk-loads/generate", new { count = 36_000 });
        response.EnsureSuccessStatusCode();
        var id = (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!.BulkLoadId;
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        BulkLoadResponse load;
        do
        {
            await Task.Delay(200, timeout.Token);
            load = (await client.GetFromJsonAsync<BulkLoadResponse>($"/api/products/bulk-loads/{id}", timeout.Token))!;
        }
        while (load.Status is "Pendiente" or "EnProceso");

        Assert.Equal("Completada", load.Status);
        var lines = Convert.ToInt64(await ScalarAsync(connectionString, "SELECT count(*) FROM \"OrderDetails\""));
        output.WriteLine($"Líneas: {lines}.");
        Assert.True(lines >= 100_000, $"Solo hay {lines} líneas.");

        foreach (var report in new[] { "top-products", "sales-by-employee" })
        {
            var times = new List<double>(Queries);
            for (var i = 0; i < Queries; i++)
            {
                var stopwatch = Stopwatch.StartNew();
                (await client.GetAsync($"/api/reports/{report}")).EnsureSuccessStatusCode();
                times.Add(stopwatch.Elapsed.TotalMilliseconds);
            }

            var p95 = times.Order().ElementAt((int)Math.Ceiling(Queries * 0.95) - 1);
            output.WriteLine($"{report}: p95 {p95:F0} ms.");
            Assert.True(p95 <= 1_000, $"{report}: p95 {p95:F0} ms.");
        }
    }

    private static async Task<object?> ScalarAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteScalarAsync();
    }
}
