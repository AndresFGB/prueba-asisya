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
                    seed.BulkLoadId,
                    [
                        NewProduct(seed.BulkLoadId, seed.ServersId, "Servidor rack 1U 32 GB"),
                        NewProduct(seed.BulkLoadId, seed.ServersId, "Switch 24 puertos 1 GbE"),
                        NewProduct(seed.BulkLoadId, seed.CloudId, "Respaldo en la nube 100 GB"),
                    ],
                    CancellationToken.None);
            }

            Assert.Equal(3, await CountProductsAsync(connectionString, seed.BulkLoadId));
            var load = await ReadLoadAsync(connectionString, seed.BulkLoadId);
            Assert.Equal(1, load.ConfirmedBatches);
            Assert.Equal(3, load.Inserted);
        });
    }

    [Fact]
    public async Task A_too_long_name_rolls_back_the_whole_batch()
    {
        await InDatabaseAsync(async connectionString =>
        {
            var seed = await SeedAsync(connectionString, "EnProceso");

            await using (var context = PostgresFixture.CreateDbContext(connectionString))
            {
                var writer = new BulkLoadWriter(context);
                var exception = await Assert.ThrowsAsync<PostgresException>(() => writer.WriteBatchAsync(
                    seed.BulkLoadId,
                    [
                        NewProduct(seed.BulkLoadId, seed.ServersId, "Servidor rack 1U 32 GB"),
                        NewProduct(seed.BulkLoadId, seed.ServersId, new string('x', 41)),
                        NewProduct(seed.BulkLoadId, seed.ServersId, "Switch 24 puertos 1 GbE"),
                    ],
                    CancellationToken.None));
                Assert.Equal("22001", exception.SqlState);
            }

            Assert.Equal(0, await CountProductsAsync(connectionString, seed.BulkLoadId));
            var load = await ReadLoadAsync(connectionString, seed.BulkLoadId);
            Assert.Equal(0, load.ConfirmedBatches);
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
                    seed.BulkLoadId,
                    [product],
                    CancellationToken.None));
            }

            Assert.Equal(0, await CountProductsAsync(connectionString, seed.BulkLoadId));
        });
    }

    [Fact]
    public async Task Writing_on_a_pending_load_throws_and_leaves_no_products()
    {
        await InDatabaseAsync(async connectionString =>
        {
            var seed = await SeedAsync(connectionString, "Pendiente");

            await using (var context = PostgresFixture.CreateDbContext(connectionString))
            {
                var writer = new BulkLoadWriter(context);
                await Assert.ThrowsAsync<InvalidOperationException>(() => writer.WriteBatchAsync(
                    seed.BulkLoadId,
                    [NewProduct(seed.BulkLoadId, seed.ServersId, "Servidor rack 1U 32 GB")],
                    CancellationToken.None));
            }

            Assert.Equal(0, await CountProductsAsync(connectionString, seed.BulkLoadId));
        });
    }

    [Fact]
    public async Task Complete_sets_the_status_and_the_finish_time_only_when_in_progress()
    {
        await InDatabaseAsync(async connectionString =>
        {
            var inProgress = await SeedAsync(connectionString, "EnProceso", "u1");
            var pending = await SeedAsync(connectionString, "Pendiente", "u2");

            await using (var context = PostgresFixture.CreateDbContext(connectionString))
            {
                var writer = new BulkLoadWriter(context);
                await writer.CompleteAsync(inProgress.BulkLoadId, Now, CancellationToken.None);
                await writer.CompleteAsync(pending.BulkLoadId, Now, CancellationToken.None);
            }

            var completed = await ReadLoadAsync(connectionString, inProgress.BulkLoadId);
            Assert.Equal("Completada", completed.Status);
            Assert.Equal(Now, completed.FinishedAt);

            var untouched = await ReadLoadAsync(connectionString, pending.BulkLoadId);
            Assert.Equal("Pendiente", untouched.Status);
            Assert.Null(untouched.FinishedAt);
        });
    }

    [Fact]
    public async Task Fail_sets_the_status_to_failed()
    {
        await InDatabaseAsync(async connectionString =>
        {
            var seed = await SeedAsync(connectionString, "EnProceso");

            await using (var context = PostgresFixture.CreateDbContext(connectionString))
            {
                var writer = new BulkLoadWriter(context);
                await writer.FailAsync(seed.BulkLoadId, Now, CancellationToken.None);
            }

            var load = await ReadLoadAsync(connectionString, seed.BulkLoadId);
            Assert.Equal("Fallida", load.Status);
            Assert.Equal(Now, load.FinishedAt);
        });
    }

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
                 "TotalBatches","ConfirmedBatches","Inserted","Status")
            VALUES (@user, @now, 'Generador', 100, 10, 10, 0, 0, @status)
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
