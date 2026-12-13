using Catalog.Domain.Entities;
using Catalog.Infrastructure.Persistence;
using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Persistence;

/// <summary>Toma concurrente de cargas con FOR UPDATE SKIP LOCKED (R26NF).</summary>
[Collection(PostgresCollection.Name)]
public class BulkLoadQueueTests(PostgresFixture fixture)
{
    private static readonly DateTime Now = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Lease = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Claim_takes_the_lowest_pending_load_and_marks_it_in_progress()
    {
        await InDatabaseAsync(async connectionString =>
        {
            await using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();
                var userId = await InsertUserAsync(connection);
                await InsertLoadAsync(connection, userId, "Pendiente");
                await InsertLoadAsync(connection, userId, "Pendiente");
            }

            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var queue = new BulkLoadQueue(context);

            var load = await queue.TryClaimNextAsync("r1", Now, Lease, CancellationToken.None);

            Assert.NotNull(load);
            Assert.Equal(1, load.BulkLoadId);
            Assert.Equal(BulkLoadStatus.EnProceso, load.Status);
            Assert.Equal("r1", load.ProcessedBy);
            Assert.Equal(Now, load.StartedAt);
        });
    }

    [Fact]
    public async Task Claim_returns_null_without_pending_loads()
    {
        await InDatabaseAsync(async connectionString =>
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var queue = new BulkLoadQueue(context);

            var load = await queue.TryClaimNextAsync("r1", Now, Lease, CancellationToken.None);

            Assert.Null(load);
        });
    }

    [Fact]
    public async Task Claim_skips_a_completed_load()
    {
        await InDatabaseAsync(async connectionString =>
        {
            await using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();
                var userId = await InsertUserAsync(connection);
                await InsertLoadAsync(connection, userId, "Completada");
            }

            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var queue = new BulkLoadQueue(context);

            var load = await queue.TryClaimNextAsync("r1", Now, Lease, CancellationToken.None);

            Assert.Null(load);
        });
    }

    [Fact]
    public async Task An_abandoned_load_is_resumed_once_its_lease_expires()
    {
        await InDatabaseAsync(async connectionString =>
        {
            await using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();
                await InsertLoadAsync(connection, await InsertUserAsync(connection), "Pendiente");
            }

            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var queue = new BulkLoadQueue(context);
            await queue.TryClaimNextAsync("caida", Now, Lease, CancellationToken.None);

            Assert.Null(await queue.TryClaimNextAsync("r2", Now.AddSeconds(29), Lease, CancellationToken.None));
            var load = await queue.TryClaimNextAsync("r2", Now.AddSeconds(31), Lease, CancellationToken.None);

            Assert.Equal(("r2", 1, (DateTime?)Now), (load!.ProcessedBy, load.ResumeCount, load.StartedAt));
            var log = Assert.Single(context.AuditLogs.ToList());
            Assert.Equal(("Reanudar", "1"), (log.Action, log.EntityId));
            Assert.Contains("lote 1, filas 1 a 10", log.NewValues, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task Concurrent_claims_take_ten_distinct_loads()
    {
        await InDatabaseAsync(async connectionString =>
        {
            await using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();
                var userId = await InsertUserAsync(connection);
                for (var i = 0; i < 10; i++)
                {
                    await InsertLoadAsync(connection, userId, "Pendiente");
                }
            }

            var claims = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
            {
                await using var context = PostgresFixture.CreateDbContext(connectionString);
                var queue = new BulkLoadQueue(context);
                return await queue.TryClaimNextAsync("r1", Now, Lease, CancellationToken.None);
            }));

            Assert.All(claims, Assert.NotNull);
            Assert.Equal(10, claims.Select(load => load!.BulkLoadId).Distinct().Count());
        });
    }

    private static async Task<int> InsertUserAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO \"Users\" (\"UserName\",\"PasswordHash\") VALUES ('u','x') RETURNING \"UserId\"",
            connection);

        return (int)(await command.ExecuteScalarAsync())!;
    }

    private static async Task InsertLoadAsync(NpgsqlConnection connection, int requestedBy, string status)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO "BulkLoads"
                ("RequestedBy","RequestedAt","Source","Requested","BatchSize",
                 "TotalBatches","ConfirmedBatches","Inserted","Status")
            VALUES (@user, @now, 'Generador', 100, 10, 10, 0, 0, @status)
            """,
            connection);
        command.Parameters.AddWithValue("user", requestedBy);
        command.Parameters.AddWithValue("now", Now);
        command.Parameters.AddWithValue("status", status);

        await command.ExecuteNonQueryAsync();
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
}
