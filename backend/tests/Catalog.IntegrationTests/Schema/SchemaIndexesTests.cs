using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Schema;

/// <summary>Índices del modelo (S-16): uno por columna, sin duplicados.</summary>
[Collection(PostgresCollection.Name)]
public class SchemaIndexesTests(PostgresFixture fixture)
{
    private static readonly (string Table, string Column, bool Unique)[] Expected =
    [
        ("Categories", "CategoryName", true),
        ("Products", "CategoryId", false),
        ("Products", "ProductName", false),
        ("Products", "SupplierId", false),
        ("Products", "UnitPrice", false),
        ("Suppliers", "CompanyName", false),
        ("Suppliers", "PostalCode", false),
        ("Users", "UserName", true),
    ];

    [Fact]
    public async Task Schema_has_exactly_one_index_per_model_column()
    {
        const string sql = """
            SELECT t.relname, a.attname, ix.indisunique, ix.indnatts
            FROM pg_index ix
            JOIN pg_class i ON i.oid = ix.indexrelid
            JOIN pg_class t ON t.oid = ix.indrelid
            JOIN pg_namespace n ON n.oid = t.relnamespace
            JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = ix.indkey[0]
            WHERE n.nspname = 'public'
              AND NOT ix.indisprimary
              AND t.relname IN ('Products', 'Categories', 'Suppliers', 'Users')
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

        Assert.Equal(Expected.Order(), actual.Order());
    }
}
