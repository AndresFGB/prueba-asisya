using Catalog.Domain.Entities;
using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Schema;

/// <summary>
/// Restricciones del esquema contra PostgreSQL real: R01I, R02I, R03I (parte de base de datos),
/// R11I y R17I. Cada prueba trabaja en una transacción que se revierte al terminar.
/// </summary>
[Collection(PostgresCollection.Name)]
public class SchemaConstraintsTests(PostgresFixture fixture)
{
    private const string NotNullViolation = "23502";
    private const string ForeignKeyViolation = "23503";
    private const string UniqueViolation = "23505";
    private const string CheckViolation = "23514";
    private const string StringTooLong = "22001";

    [Fact]
    public async Task Product_without_name_is_rejected() =>
        await AssertRejectedAsync(NotNullViolation, "INSERT INTO \"Products\" (\"ProductName\") VALUES (NULL)");

    [Fact]
    public async Task Product_name_longer_than_40_is_rejected() =>
        await AssertRejectedAsync(
            StringTooLong,
            "INSERT INTO \"Products\" (\"ProductName\") VALUES (@name)",
            ("name", new string('x', 41)));

    [Theory]
    [InlineData("UnitPrice", -0.01)]
    [InlineData("UnitsInStock", -1)]
    [InlineData("UnitsOnOrder", -1)]
    [InlineData("ReorderLevel", -1)]
    public async Task Negative_numeric_value_is_rejected(string column, double value) =>
        await AssertRejectedAsync(
            CheckViolation,
            $"INSERT INTO \"Products\" (\"ProductName\", \"{column}\") VALUES ('Servidor', @value)",
            ("value", column == "UnitPrice" ? (object)(decimal)value : (short)value));

    [Fact]
    public async Task Zero_values_are_accepted()
    {
        await InTransactionAsync(async (connection, transaction) =>
        {
            var inserted = await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT INTO "Products" ("ProductName", "UnitPrice", "UnitsInStock", "UnitsOnOrder", "ReorderLevel")
                VALUES ('Servidor', 0, 0, 0, 0)
                """);
            Assert.Equal(1, inserted);
        });
    }

    [Fact]
    public async Task Product_with_only_a_name_gets_the_defaults()
    {
        await InTransactionAsync(async (connection, transaction) =>
        {
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO "Products" ("ProductName") VALUES ('Servidor')
                RETURNING "UnitPrice", "UnitsInStock", "UnitsOnOrder", "ReorderLevel", "Discontinued"
                """,
                connection,
                transaction);
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());

            Assert.Equal(0m, reader.GetDecimal(0));
            Assert.Equal(0, reader.GetInt16(1));
            Assert.Equal(0, reader.GetInt16(2));
            Assert.Equal(0, reader.GetInt16(3));
            Assert.False(reader.GetBoolean(4));
        });
    }

    [Fact]
    public async Task Explicit_nulls_in_optional_columns_are_accepted()
    {
        await InTransactionAsync(async (connection, transaction) =>
        {
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO "Products" ("ProductName", "UnitPrice", "UnitsInStock", "UnitsOnOrder", "ReorderLevel", "Discontinued")
                VALUES ('Servidor', NULL, NULL, NULL, NULL, NULL)
                RETURNING "UnitPrice", "UnitsInStock", "UnitsOnOrder", "ReorderLevel", "Discontinued"
                """,
                connection,
                transaction);
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());

            for (var ordinal = 0; ordinal < 5; ordinal++)
            {
                Assert.True(reader.IsDBNull(ordinal));
            }
        });
    }

    [Fact]
    public async Task Product_created_with_ef_core_and_only_a_name_gets_the_defaults()
    {
        await using var context = fixture.CreateDbContext();
        await using var transaction = await context.Database.BeginTransactionAsync();

        var product = new Product { ProductName = "Servidor" };
        context.Products.Add(product);
        await context.SaveChangesAsync();

        Assert.Equal(0m, product.UnitPrice);
        Assert.Equal((short)0, product.UnitsInStock);
        Assert.Equal((short)0, product.UnitsOnOrder);
        Assert.Equal((short)0, product.ReorderLevel);
        Assert.False(product.Discontinued);
        Assert.Null(product.SupplierId);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task Duplicate_category_name_is_rejected()
    {
        await InTransactionAsync(async (connection, transaction) =>
        {
            await ExecuteAsync(connection, transaction, "INSERT INTO \"Categories\" (\"CategoryName\") VALUES ('SERVIDORES')");

            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                ExecuteAsync(connection, transaction, "INSERT INTO \"Categories\" (\"CategoryName\") VALUES ('SERVIDORES')"));
            Assert.Equal(UniqueViolation, exception.SqlState);
        });
    }

    [Theory]
    [InlineData("CategoryId")]
    [InlineData("SupplierId")]
    public async Task Nonexistent_foreign_key_is_rejected(string column) =>
        await AssertRejectedAsync(
            ForeignKeyViolation,
            $"INSERT INTO \"Products\" (\"ProductName\", \"{column}\") VALUES ('Servidor', 999999)");

    [Fact]
    public async Task Product_referencing_an_existing_category_is_accepted()
    {
        await InTransactionAsync(async (connection, transaction) =>
        {
            await using var command = new NpgsqlCommand(
                """
                WITH category AS (
                    INSERT INTO "Categories" ("CategoryName") VALUES ('CLOUD') RETURNING "CategoryId"
                )
                INSERT INTO "Products" ("ProductName", "CategoryId")
                SELECT 'Máquina virtual', "CategoryId" FROM category
                """,
                connection,
                transaction);
            Assert.Equal(1, await command.ExecuteNonQueryAsync());
        });
    }

    [Fact]
    public async Task Product_without_supplier_is_saved_with_empty_supplier()
    {
        await InTransactionAsync(async (connection, transaction) =>
        {
            await using var command = new NpgsqlCommand(
                "INSERT INTO \"Products\" (\"ProductName\") VALUES ('Servidor') RETURNING \"SupplierId\"",
                connection,
                transaction);
            Assert.Equal(DBNull.Value, await command.ExecuteScalarAsync());
        });
    }

    [Fact]
    public async Task Supplier_without_company_name_is_rejected() =>
        await AssertRejectedAsync(NotNullViolation, "INSERT INTO \"Suppliers\" (\"City\") VALUES ('Bogotá')");

    private async Task AssertRejectedAsync(string sqlState, string sql, params (string Name, object Value)[] parameters)
    {
        await InTransactionAsync(async (connection, transaction) =>
        {
            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                ExecuteAsync(connection, transaction, sql, parameters));
            Assert.Equal(sqlState, exception.SqlState);
        });
    }

    private async Task InTransactionAsync(Func<NpgsqlConnection, NpgsqlTransaction, Task> action)
    {
        await using var connection = await fixture.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            await action(connection, transaction);
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }

    private static async Task<int> ExecuteAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return await command.ExecuteNonQueryAsync();
    }
}
