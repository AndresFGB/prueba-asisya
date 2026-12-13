using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Schema;

/// <summary>
/// Índices del modelo (S-16) e índice de trigramas del nombre del producto (R10F, R39NF, AD-03).
/// </summary>
[Collection(PostgresCollection.Name)]
public class SchemaIndexesTests(PostgresFixture fixture)
{
    private const string TrigramIndex = "IX_Products_ProductName_Trgm";

    private static readonly (string Table, string Column, bool Unique)[] ExpectedBTree =
    [
        ("Categories", "CategoryName", true),
        ("Customers", "City", false),
        ("Customers", "CompanyName", false),
        ("Customers", "PostalCode", false),
        ("Customers", "Region", false),
        ("Employees", "LastName", false),
        ("Employees", "PostalCode", false),
        ("Employees", "ReportsTo", false),
        ("OrderDetails", "ProductId", false),
        ("Orders", "CustomerId", false),
        ("Orders", "EmployeeId", false),
        ("Orders", "OrderDate", false),
        ("Orders", "ShipPostalCode", false),
        ("Orders", "ShipVia", false),
        ("Orders", "ShippedDate", false),
        ("Products", "CategoryId", false),
        ("Products", "ProductName", false),
        ("Products", "SupplierId", false),
        ("Products", "UnitPrice", false),
        ("Suppliers", "CompanyName", false),
        ("Suppliers", "PostalCode", false),
        ("Users", "UserName", true),
    ];

    [Fact]
    public async Task Schema_has_exactly_one_btree_index_per_model_column()
    {
        const string sql = """
            SELECT t.relname, a.attname, ix.indisunique, ix.indnatts
            FROM pg_index ix
            JOIN pg_class i ON i.oid = ix.indexrelid
            JOIN pg_am am ON am.oid = i.relam
            JOIN pg_class t ON t.oid = ix.indrelid
            JOIN pg_namespace n ON n.oid = t.relnamespace
            JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = ix.indkey[0]
            WHERE n.nspname = 'public'
              AND NOT ix.indisprimary
              AND am.amname = 'btree'
              -- Posición única dentro de la carga (R08I): no es un índice del modelo.
              AND i.relname <> 'IX_Products_BulkLoadId_LoadPosition'
              AND t.relname IN ('Products', 'Categories', 'Suppliers', 'Users', 'Customers', 'Employees', 'Orders', 'OrderDetails')
            """;

        await using var connection = await fixture.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);

        var actual = new List<(string Table, string Column, bool Unique)>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            Assert.Equal(1, reader.GetInt16(3));
            actual.Add((reader.GetString(0), reader.GetString(1), reader.GetBoolean(2)));
        }

        Assert.Equal(ExpectedBTree.Order(), actual.Order());
    }

    [Fact]
    public async Task Trigram_extension_is_installed()
    {
        await using var connection = await fixture.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT count(*) FROM pg_extension WHERE extname = 'pg_trgm'", connection);

        Assert.Equal(1L, (long)(await command.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task Products_have_a_gin_trigram_index_on_the_name()
    {
        const string sql = """
            SELECT am.amname, oc.opcname, a.attname
            FROM pg_index ix
            JOIN pg_class i ON i.oid = ix.indexrelid
            JOIN pg_class t ON t.oid = ix.indrelid
            JOIN pg_namespace n ON n.oid = t.relnamespace
            JOIN pg_am am ON am.oid = i.relam
            JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = ix.indkey[0]
            JOIN pg_opclass oc ON oc.oid = ix.indclass[0]
            WHERE n.nspname = 'public'
              AND t.relname = 'Products'
              AND i.relname = @index
            """;

        await using var connection = await fixture.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("index", TrigramIndex);

        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(("gin", "gin_trgm_ops", "ProductName"),
            (reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        Assert.False(await reader.ReadAsync());
    }

    [Fact]
    public async Task Partial_name_search_uses_the_trigram_index()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            await using (var insert = new NpgsqlCommand(
                """
                INSERT INTO "Products" ("ProductName")
                SELECT 'Equipo ' || g FROM generate_series(1, 50000) AS g;

                INSERT INTO "Products" ("ProductName")
                SELECT 'Servidor ' || g FROM generate_series(1, 5) AS g;

                ANALYZE "Products";
                """, connection))
            {
                Assert.Equal(50005, await insert.ExecuteNonQueryAsync());
            }

            await using var explain = new NpgsqlCommand(
                """
                EXPLAIN SELECT "ProductId" FROM "Products" WHERE "ProductName" ILIKE '%serv%'
                """, connection);

            var plan = new List<string>();
            await using var reader = await explain.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                plan.Add(reader.GetString(0));
            }

            Assert.Contains(plan, line => line.Contains(TrigramIndex, StringComparison.Ordinal));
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
