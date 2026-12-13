using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Schema;

/// <summary>Restricciones de Orders y OrderDetails (R15I, R16I).</summary>
[Collection(PostgresCollection.Name)]
public class OrderConstraintsTests(PostgresFixture fixture)
{
    [Theory]
    [InlineData("""INSERT INTO "Orders" ("OrderDate", "Status") VALUES (now(), 'Enviada')""")]
    [InlineData("""INSERT INTO "Orders" ("OrderDate", "Status", "Freight") VALUES (now(), 'Pendiente', -1)""")]
    [InlineData("""INSERT INTO "OrderDetails" VALUES (@order, @product, 1, 0, 0)""")]
    [InlineData("""INSERT INTO "OrderDetails" VALUES (@order, @product, 1, 1, 1.01)""")]
    [InlineData("""INSERT INTO "OrderDetails" VALUES (@order, @product, -1, 1, 0)""")]
    public async Task Invalid_values_are_rejected(string sql)
    {
        await using var connection = new NpgsqlConnection(await fixture.CreateDatabaseAsync());
        await connection.OpenAsync();
        var order = await InsertAsync(
            connection,
            """INSERT INTO "Orders" ("OrderDate", "Status") VALUES (now(), 'Pendiente') RETURNING "OrderId" """);
        var product = await InsertAsync(
            connection,
            """INSERT INTO "Products" ("ProductName") VALUES ('VM') RETURNING "ProductId" """);

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("order", order);
        command.Parameters.AddWithValue("product", product);

        var exception = await Assert.ThrowsAsync<PostgresException>(command.ExecuteNonQueryAsync);

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    private static async Task<int> InsertAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return (int)(await command.ExecuteScalarAsync())!;
    }
}
