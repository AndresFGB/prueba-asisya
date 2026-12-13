using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Schema;

/// <summary>
/// Restricciones de BulkLoads y de Products.BulkLoadId contra PostgreSQL real: estados
/// permitidos y llaves foráneas (R09I, R01I). Cada prueba usa una base propia.
/// </summary>
[Collection(PostgresCollection.Name)]
public class BulkLoadConstraintsTests(PostgresFixture fixture)
{
    private const string CheckViolation = "23514";
    private const string ForeignKeyViolation = "23503";

    [Fact]
    public async Task Valid_load_with_an_existing_user_is_saved()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            var userId = await InsertUserAsync(connection);

            var bulkLoadId = await InsertLoadAsync(connection, userId, "Pendiente");

            Assert.True(bulkLoadId > 0);
        }
        finally
        {
            await DropDatabaseAsync(connectionString);
        }
    }

    [Fact]
    public async Task Load_with_an_unknown_status_is_rejected()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            var userId = await InsertUserAsync(connection);

            var exception = await Assert.ThrowsAsync<PostgresException>(
                () => InsertLoadAsync(connection, userId, "Otro"));

            Assert.Equal(CheckViolation, exception.SqlState);
        }
        finally
        {
            await DropDatabaseAsync(connectionString);
        }
    }

    [Fact]
    public async Task Load_with_a_nonexistent_user_is_rejected()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            var exception = await Assert.ThrowsAsync<PostgresException>(
                () => InsertLoadAsync(connection, 999_999, "Pendiente"));

            Assert.Equal(ForeignKeyViolation, exception.SqlState);
        }
        finally
        {
            await DropDatabaseAsync(connectionString);
        }
    }

    [Fact]
    public async Task Product_with_a_nonexistent_bulk_load_is_rejected()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                """
                INSERT INTO "Products" ("ProductName", "BulkLoadId")
                VALUES ('Servidor', 999999)
                """,
                connection);

            var exception = await Assert.ThrowsAsync<PostgresException>(
                () => command.ExecuteNonQueryAsync());

            Assert.Equal(ForeignKeyViolation, exception.SqlState);
        }
        finally
        {
            await DropDatabaseAsync(connectionString);
        }
    }

    private static async Task<int> InsertUserAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand(
            "INSERT INTO \"Users\" (\"UserName\",\"PasswordHash\") VALUES ('u','x') RETURNING \"UserId\"",
            connection);

        return (int)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<int> InsertLoadAsync(NpgsqlConnection connection, int requestedBy, string status)
    {
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO "BulkLoads"
                ("RequestedBy","RequestedAt","Source","Requested","BatchSize",
                 "TotalBatches","ConfirmedBatches","Inserted","Status")
            VALUES (@user, now(), 'Generador', 10, 5, 2, 0, 0, @status)
            RETURNING "BulkLoadId"
            """,
            connection);
        command.Parameters.AddWithValue("user", requestedBy);
        command.Parameters.AddWithValue("status", status);

        return (int)(await command.ExecuteScalarAsync())!;
    }

    private async Task DropDatabaseAsync(string connectionString)
    {
        var name = new NpgsqlConnectionStringBuilder(connectionString).Database;
        await using var connection = await fixture.OpenConnectionAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }
}
