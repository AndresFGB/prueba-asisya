using Catalog.Application.BulkLoads;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Persistence;
using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Persistence;

/// <summary>Lote transaccional con COPY binario y avance de la carga (R23NF, R09I).</summary>
[Collection(PostgresCollection.Name)]
public class BulkLoadWriterTests(PostgresFixture fixture)
{
    private static readonly DateTime Now = new(2026, 12, 12, 11, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Batch_of_three_inserts_the_products_and_confirms_one_batch()
    {
        await InDatabaseAsync(async connectionString =>
        {
            var seed = await SeedAsync(connectionString, "EnProceso");

            await using (var context = PostgresFixture.CreateDbContext(connectionString))
            {
                var writer = new BulkLoadWriter(context);
                await writer.WriteBatchAsync(
                    Batch(seed.BulkLoadId),
                    [
                        NewProduct(seed.BulkLoadId, seed.ServersId, "Servidor rack 1U 32 GB"),
                        NewProduct(seed.BulkLoadId, seed.ServersId, "Switch 24 puertos 1 GbE"),
                        NewProduct(seed.BulkLoadId, seed.CloudId, "Respaldo en la nube 100 GB"),
                    ],
                    [],
                    CancellationToken.None);
            }

            Assert.Equal(3, await CountProductsAsync(connectionString, seed.BulkLoadId));
            var load = await ReadLoadAsync(connectionString, seed.BulkLoadId);
            Assert.Equal(1, load.ConfirmedBatches);
            Assert.Equal(3, load.Inserted);
        });
    }

    [Fact]
    public async Task A_too_long_name_is_isolated_and_the_rest_of_the_batch_is_saved()
    {
        await InDatabaseAsync(async connectionString =>
        {
            var seed = await SeedAsync(connectionString, "EnProceso");

            await using var context = PostgresFixture.CreateDbContext(connectionString);
            await new BulkLoadWriter(context).WriteBatchAsync(
                Batch(seed.BulkLoadId),
                [
                    NewProduct(seed.BulkLoadId, seed.ServersId, "Servidor rack 1U 32 GB"),
                    NewProduct(seed.BulkLoadId, seed.ServersId, new string('x', 41)),
                    NewProduct(seed.BulkLoadId, seed.ServersId, "Switch 24 puertos 1 GbE"),
                ],
                [],
                CancellationToken.None);

            Assert.Equal(2, await CountProductsAsync(connectionString, seed.BulkLoadId));
            var load = await ReadLoadAsync(connectionString, seed.BulkLoadId);
            Assert.Equal((1, 2), (load.ConfirmedBatches, load.Inserted));
            var error = Assert.Single(context.BulkLoadErrors.ToList());
            Assert.Equal((2, 1, "22001"), (error.Position, error.BatchNumber, error.Code));
        });
    }

    [Fact]
    public async Task Writing_a_confirmed_batch_again_does_not_add_products()
    {
        await InDatabaseAsync(async connectionString =>
        {
            var seed = await SeedAsync(connectionString, "EnProceso");

            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var writer = new BulkLoadWriter(context);
            for (var attempt = 0; attempt < 2; attempt++)
            {
                await writer.WriteBatchAsync(
                    Batch(seed.BulkLoadId),
                    [NewProduct(seed.BulkLoadId, seed.ServersId, "Servidor rack 1U 32 GB")],
                    [],
                    CancellationToken.None);
            }

            Assert.Equal(1, await CountProductsAsync(connectionString, seed.BulkLoadId));
            var load = await ReadLoadAsync(connectionString, seed.BulkLoadId);
            Assert.Equal((1, 1), (load.ConfirmedBatches, load.Inserted));
        });
    }

    [Fact]
    public async Task A_product_without_price_is_rejected_before_writing()
    {
        await InDatabaseAsync(async connectionString =>
        {
            var seed = await SeedAsync(connectionString, "EnProceso");
            var product = NewProduct(seed.BulkLoadId, seed.ServersId, "Servidor rack 1U 32 GB");
            product.UnitPrice = null;

            await using (var context = PostgresFixture.CreateDbContext(connectionString))
            {
                var writer = new BulkLoadWriter(context);
                await Assert.ThrowsAsync<ArgumentException>(() => writer.WriteBatchAsync(
                    Batch(seed.BulkLoadId),
                    [product],
                    [],
                    CancellationToken.None));
            }

            Assert.Equal(0, await CountProductsAsync(connectionString, seed.BulkLoadId));
        });
    }

    [Fact]
    public async Task Writing_on_a_load_of_another_replica_leaves_no_products()
    {
        await InDatabaseAsync(async connectionString =>
        {
            var seed = await SeedAsync(connectionString, "EnProceso");

            await using var context = PostgresFixture.CreateDbContext(connectionString);
            await new BulkLoadWriter(context).WriteBatchAsync(
                Batch(seed.BulkLoadId) with { Owner = "otra" },
                [NewProduct(seed.BulkLoadId, seed.ServersId, "Servidor rack 1U 32 GB")],
                [],
                CancellationToken.None);

            Assert.Equal(0, await CountProductsAsync(connectionString, seed.BulkLoadId));
        });
    }

    [Theory]
    [InlineData("EnProceso", "Fallida")]
    [InlineData("Pendiente", "Pendiente")]
    public async Task Finish_sets_the_status_only_when_in_progress(string status, string expected)
    {
        await InDatabaseAsync(async connectionString =>
        {
            var seed = await SeedAsync(connectionString, status);

            await using (var context = PostgresFixture.CreateDbContext(connectionString))
            {
                await new BulkLoadWriter(context).FinishAsync(seed.BulkLoadId, "r1", Now, CancellationToken.None);
            }

            var load = await ReadLoadAsync(connectionString, seed.BulkLoadId);
            Assert.Equal(expected, load.Status);
            Assert.Equal(status == "EnProceso" ? Now : null, load.FinishedAt);
        });
    }

    private static BulkBatch Batch(int bulkLoadId) => new(bulkLoadId, "r1", 1, 1, 3, 1_000);

    private static Product NewProduct(int bulkLoadId, int categoryId, string name) =>
        new()
        {
            ProductName = name,
            CategoryId = categoryId,
            QuantityPerUnit = "1 unidad",
            UnitPrice = 10.50m,
            UnitsInStock = 5,
            UnitsOnOrder = 2,
            ReorderLevel = 1,
            Discontinued = false,
            BulkLoadId = bulkLoadId,
        };

    private static async Task<Seed> SeedAsync(string connectionString, string status, string userName = "u")
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        int userId;
        await using (var user = new NpgsqlCommand(
            "INSERT INTO \"Users\" (\"UserName\",\"PasswordHash\") VALUES (@name,'x') RETURNING \"UserId\"",
            connection))
        {
            user.Parameters.AddWithValue("name", userName);
            userId = (int)(await user.ExecuteScalarAsync())!;
        }

        var serversId = await InsertCategoryAsync(connection, "SERVIDORES");
        var cloudId = await InsertCategoryAsync(connection, "CLOUD");

        await using var load = new NpgsqlCommand(
            """
            INSERT INTO "BulkLoads"
                ("RequestedBy","RequestedAt","Source","Requested","BatchSize",
                 "TotalBatches","ConfirmedBatches","Inserted","Status","ProcessedBy")
            VALUES (@user, @now, 'Generador', 100, 10, 10, 0, 0, @status, 'r1')
            RETURNING "BulkLoadId"
            """,
            connection);
        load.Parameters.AddWithValue("user", userId);
        load.Parameters.AddWithValue("now", Now);
        load.Parameters.AddWithValue("status", status);

        var bulkLoadId = (int)(await load.ExecuteScalarAsync())!;
        return new Seed(bulkLoadId, serversId, cloudId);
    }

    private static async Task<int> InsertCategoryAsync(NpgsqlConnection connection, string name)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO "Categories" ("CategoryName") VALUES (@name)
            ON CONFLICT ("CategoryName") DO UPDATE SET "CategoryName" = EXCLUDED."CategoryName"
            RETURNING "CategoryId"
            """,
            connection);
        command.Parameters.AddWithValue("name", name);

        return (int)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<int> CountProductsAsync(string connectionString, int bulkLoadId)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT count(*) FROM \"Products\" WHERE \"BulkLoadId\" = @id",
            connection);
        command.Parameters.AddWithValue("id", bulkLoadId);

        return (int)(long)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<LoadState> ReadLoadAsync(string connectionString, int bulkLoadId)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT "Status", "ConfirmedBatches", "Inserted", "FinishedAt"
            FROM "BulkLoads" WHERE "BulkLoadId" = @id
            """,
            connection);
        command.Parameters.AddWithValue("id", bulkLoadId);

        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return new LoadState(
            reader.GetString(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.IsDBNull(3) ? null : reader.GetDateTime(3));
    }

    private async Task InDatabaseAsync(Func<string, Task> action)
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        try
        {
            await action(connectionString);
        }
        finally
        {
            await DropDatabaseAsync(connectionString);
        }
    }

    private async Task DropDatabaseAsync(string connectionString)
    {
        var name = new NpgsqlConnectionStringBuilder(connectionString).Database;
        await using var connection = await fixture.OpenConnectionAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed record Seed(int BulkLoadId, int ServersId, int CloudId);

    private sealed record LoadState(string Status, int ConfirmedBatches, int Inserted, DateTime? FinishedAt);
}
