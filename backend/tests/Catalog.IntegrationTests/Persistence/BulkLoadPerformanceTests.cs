using System.Diagnostics;
using Catalog.Application.BulkLoads;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.BulkLoads;
using Catalog.Infrastructure.Persistence;
using Catalog.IntegrationTests.Infrastructure;
using Npgsql;
using Xunit.Abstractions;

namespace Catalog.IntegrationTests.Persistence;

/// <summary>Dos lotes de COPY frente a 10.000 INSERT sueltos (R01NF).</summary>
[Collection(PostgresCollection.Name)]
public class BulkLoadPerformanceTests(PostgresFixture fixture, ITestOutputHelper output)
{
    [Fact]
    public async Task Batches_are_at_least_five_times_faster_than_row_by_row()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        try
        {
            var seed = await SeedAsync(connectionString);
            var generator = new ProductGenerator();
            var random = new SystemRandomSource();
            var categories = new BulkLoadCategories(seed.ServersId, seed.CloudId);
            var batchProducts = generator.Generate(10_000, seed.BulkLoadId, categories, random);
            var singleProducts = generator.Generate(10_000, seed.BulkLoadId, categories, random);

            // La primera escritura paga costos de una sola vez (conexión, tipos de la base y compilación JIT),
            // que el caso uno por uno no mide porque parte de una conexión ya abierta. Se hacen antes de medir.
            await using (var context = PostgresFixture.CreateDbContext(connectionString))
            {
                await new BulkLoadWriter(context).WriteBatchAsync(
                    Batch(seed.BulkLoadId, 1),
                    generator.Generate(100, seed.BulkLoadId, categories, random),
                    [],
                    CancellationToken.None);
            }

            var stopwatch = Stopwatch.StartNew();
            await using (var context = PostgresFixture.CreateDbContext(connectionString))
            {
                var writer = new BulkLoadWriter(context);
                await writer.WriteBatchAsync(
                    Batch(seed.BulkLoadId, 2),
                    batchProducts.Take(5_000).ToArray(),
                    [],
                    CancellationToken.None);
                await writer.WriteBatchAsync(
                    Batch(seed.BulkLoadId, 3),
                    batchProducts.Skip(5_000).ToArray(),
                    [],
                    CancellationToken.None);
            }

            stopwatch.Stop();
            var batches = stopwatch.Elapsed;

            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            stopwatch.Restart();
            foreach (var product in singleProducts)
            {
                await using var command = new NpgsqlCommand(InsertSql, connection);
                command.Parameters.AddWithValue("name", product.ProductName);
                command.Parameters.AddWithValue("category", product.CategoryId!);
                command.Parameters.AddWithValue("quantity", product.QuantityPerUnit!);
                command.Parameters.AddWithValue("price", product.UnitPrice!);
                command.Parameters.AddWithValue("stock", product.UnitsInStock!);
                command.Parameters.AddWithValue("onOrder", product.UnitsOnOrder!);
                command.Parameters.AddWithValue("reorder", product.ReorderLevel!);
                command.Parameters.AddWithValue("discontinued", product.Discontinued!);
                command.Parameters.AddWithValue("load", product.BulkLoadId!);
                await command.ExecuteNonQueryAsync();
            }

            stopwatch.Stop();
            var oneByOne = stopwatch.Elapsed;

            output.WriteLine($"10.000 por lotes: {batches}.");
            output.WriteLine($"10.000 uno por uno: {oneByOne}.");
            output.WriteLine($"Razón uno por uno / lotes: {oneByOne / batches:F2}.");
            Assert.True(
                batches * 5 <= oneByOne,
                $"Lotes: {batches}; uno por uno: {oneByOne}.");
        }
        finally
        {
            await DropDatabaseAsync(connectionString);
        }
    }

    private static BulkBatch Batch(int bulkLoadId, int number) => new(bulkLoadId, "r1", number, 1, 5_000, 1_000);

    private const string InsertSql = """
        INSERT INTO "Products"
            ("ProductName","CategoryId","QuantityPerUnit","UnitPrice",
             "UnitsInStock","UnitsOnOrder","ReorderLevel","Discontinued","BulkLoadId")
        VALUES (@name,@category,@quantity,@price,@stock,@onOrder,@reorder,@discontinued,@load)
        """;

    private static async Task<Seed> SeedAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        int userId;
        await using (var user = new NpgsqlCommand(
            "INSERT INTO \"Users\" (\"UserName\",\"PasswordHash\") VALUES ('u','x') RETURNING \"UserId\"",
            connection))
        {
            userId = (int)(await user.ExecuteScalarAsync())!;
        }

        var serversId = await InsertCategoryAsync(connection, "SERVIDORES");
        var cloudId = await InsertCategoryAsync(connection, "CLOUD");

        await using var load = new NpgsqlCommand(
            """
            INSERT INTO "BulkLoads"
                ("RequestedBy","RequestedAt","Source","Requested","BatchSize",
                 "TotalBatches","ConfirmedBatches","Inserted","Status","ProcessedBy")
            VALUES (@user, @now, 'Generador', 10100, 5000, 3, 0, 0, 'EnProceso', 'r1')
            RETURNING "BulkLoadId"
            """,
            connection);
        load.Parameters.AddWithValue("user", userId);
        load.Parameters.AddWithValue("now", DateTime.UtcNow);

        return new Seed(
            (int)(await load.ExecuteScalarAsync())!,
            serversId,
            cloudId);
    }

    private static async Task<int> InsertCategoryAsync(NpgsqlConnection connection, string name)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO \"Categories\" (\"CategoryName\") VALUES (@name) RETURNING \"CategoryId\"",
            connection);
        command.Parameters.AddWithValue("name", name);

        return (int)(await command.ExecuteScalarAsync())!;
    }

    private async Task DropDatabaseAsync(string connectionString)
    {
        var name = new NpgsqlConnectionStringBuilder(connectionString).Database;
        await using var connection = await fixture.OpenConnectionAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed record Seed(int BulkLoadId, int ServersId, int CloudId);
}
