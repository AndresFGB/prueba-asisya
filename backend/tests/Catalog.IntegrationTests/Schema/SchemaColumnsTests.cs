using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Schema;

/// <summary>
/// Columnas de ED-01 a ED-03 y ED-07 a ED-12 tras las migraciones (R01I, R02I, R06I, R11I; S-19).
/// </summary>
[Collection(PostgresCollection.Name)]
public class SchemaColumnsTests(PostgresFixture fixture)
{
    /// <summary>Columna esperada: tipo, longitud o precisión, nulabilidad y valor por defecto.</summary>
    public sealed record ExpectedColumn(
        string Name,
        string DataType,
        int? MaxLength = null,
        bool Nullable = true,
        string? Default = null,
        int? Precision = null,
        int? Scale = null,
        bool IsIdentity = false);

    private static readonly Dictionary<string, ExpectedColumn[]> Expected = new()
    {
        ["Products"] =
        [
            new("ProductId", "integer", Nullable: false, IsIdentity: true),
            new("ProductName", "character varying", 40, Nullable: false),
            new("CategoryId", "integer"),
            new("SupplierId", "integer"),
            new("QuantityPerUnit", "character varying", 20),
            new("UnitPrice", "numeric", Default: "0.0", Precision: 10, Scale: 2),
            new("UnitsInStock", "smallint", Default: "0"),
            new("UnitsOnOrder", "smallint", Default: "0"),
            new("ReorderLevel", "smallint", Default: "0"),
            new("Discontinued", "boolean", Default: "false"),
            new("BulkLoadId", "integer"),
            new("LoadPosition", "integer"),
            new("CreatedBy", "integer"),
            new("CreatedAt", "timestamp with time zone"),
            new("UpdatedBy", "integer"),
            new("UpdatedAt", "timestamp with time zone"),
        ],
        ["Categories"] =
        [
            new("CategoryId", "integer", Nullable: false, IsIdentity: true),
            new("CategoryName", "character varying", 15, Nullable: false),
            new("Description", "text"),
            new("Picture", "character varying", 500),
        ],
        ["Suppliers"] =
        [
            new("SupplierId", "integer", Nullable: false, IsIdentity: true),
            new("CompanyName", "character varying", 40, Nullable: false),
            new("ContactName", "character varying", 30),
            new("ContactTitle", "character varying", 30),
            new("Address", "character varying", 60),
            new("City", "character varying", 15),
            new("Region", "character varying", 15),
            new("PostalCode", "character varying", 10),
            new("Country", "character varying", 15),
            new("Phone", "character varying", 24),
            new("Fax", "character varying", 24),
            new("HomePage", "text"),
        ],
        ["Customers"] =
        [
            new("CustomerId", "integer", Nullable: false, IsIdentity: true),
            new("CompanyName", "character varying", 40, Nullable: false),
            new("ContactName", "character varying", 30),
            new("ContactTitle", "character varying", 30),
            new("Address", "character varying", 60),
            new("City", "character varying", 15),
            new("Region", "character varying", 15),
            new("PostalCode", "character varying", 10),
            new("Country", "character varying", 15),
            new("Phone", "character varying", 24),
            new("Fax", "character varying", 24),
        ],
        ["Employees"] =
        [
            new("EmployeeId", "integer", Nullable: false, IsIdentity: true),
            new("LastName", "character varying", 20, Nullable: false),
            new("FirstName", "character varying", 10, Nullable: false),
            new("Title", "character varying", 30),
            new("TitleOfCourtesy", "character varying", 25),
            new("BirthDate", "date"),
            new("HireDate", "date"),
            new("Address", "character varying", 60),
            new("City", "character varying", 15),
            new("Region", "character varying", 15),
            new("PostalCode", "character varying", 10),
            new("Country", "character varying", 15),
            new("HomePhone", "character varying", 24),
            new("Extension", "character varying", 4),
            new("Photo", "character varying", 500),
            new("Notes", "text"),
            new("ReportsTo", "integer"),
        ],
        ["Shippers"] =
        [
            new("ShipperId", "integer", Nullable: false, IsIdentity: true),
            new("CompanyName", "character varying", 40, Nullable: false),
            new("Phone", "character varying", 24),
        ],
        ["Orders"] =
        [
            new("OrderId", "integer", Nullable: false, IsIdentity: true),
            new("CustomerId", "integer"),
            new("EmployeeId", "integer"),
            new("OrderDate", "timestamp with time zone", Nullable: false),
            new("RequiredDate", "timestamp with time zone"),
            new("ShippedDate", "timestamp with time zone"),
            new("ShipVia", "integer"),
            new("Freight", "numeric", Nullable: false, Default: "0.0", Precision: 10, Scale: 2),
            new("ShipName", "character varying", 40),
            new("ShipAddress", "character varying", 60),
            new("ShipCity", "character varying", 15),
            new("ShipRegion", "character varying", 15),
            new("ShipPostalCode", "character varying", 10),
            new("ShipCountry", "character varying", 15),
            new("Status", "character varying", 20, Nullable: false),
        ],
        ["OrderDetails"] =
        [
            new("OrderId", "integer", Nullable: false),
            new("ProductId", "integer", Nullable: false),
            new("UnitPrice", "numeric", Nullable: false, Precision: 10, Scale: 2),
            new("Quantity", "smallint", Nullable: false),
            new("Discount", "numeric", Nullable: false, Default: "0.0", Precision: 3, Scale: 2),
        ],
        ["Users"] =
        [
            new("UserId", "integer", Nullable: false, IsIdentity: true),
            new("UserName", "character varying", 50, Nullable: false),
            new("PasswordHash", "text", Nullable: false),
        ],
        ["BulkLoads"] =
        [
            new("BulkLoadId", "integer", Nullable: false, IsIdentity: true),
            new("RequestedBy", "integer", Nullable: false),
            new("RequestedAt", "timestamp with time zone", Nullable: false),
            new("Source", "character varying", 20, Nullable: false),
            new("FilePath", "character varying", 260),
            new("Requested", "integer", Nullable: false),
            new("BatchSize", "integer", Nullable: false),
            new("TotalBatches", "integer", Nullable: false),
            new("ConfirmedBatches", "integer", Nullable: false),
            new("Inserted", "integer", Nullable: false),
            new("Status", "character varying", 20, Nullable: false),
            new("ProcessedBy", "character varying", 100),
            new("StartedAt", "timestamp with time zone"),
            new("FinishedAt", "timestamp with time zone"),
            new("Target", "character varying", 20, Nullable: false, Default: "'Productos'::character varying"),
            new("Failed", "integer", Nullable: false, Default: "0"),
            new("SourceIp", "character varying", 45),
            new("Seed", "integer"),
            new("CancelRequested", "boolean", Nullable: false, Default: "false"),
            new("LeaseUntil", "timestamp with time zone"),
            new("ResumeCount", "integer", Nullable: false, Default: "0"),
            new("DoneBatches", "ARRAY", Nullable: false, Default: "'{}'::integer[]"),
        ],
        ["BulkLoadErrors"] =
        [
            new("ErrorId", "bigint", Nullable: false, IsIdentity: true),
            new("BulkLoadId", "integer", Nullable: false),
            new("Position", "integer", Nullable: false),
            new("BatchNumber", "integer", Nullable: false),
            new("Field", "character varying", 40),
            new("Code", "character varying", 40, Nullable: false),
            new("Message", "character varying", 200, Nullable: false),
        ],
        ["AuditLogs"] =
        [
            new("AuditId", "bigint", Nullable: false, IsIdentity: true),
            new("UserId", "integer"),
            new("UserName", "character varying", 50, Nullable: false),
            new("Action", "character varying", 20, Nullable: false),
            new("EntityType", "character varying", 20, Nullable: false),
            new("EntityId", "character varying", 50, Nullable: false),
            new("OccurredAt", "timestamp with time zone", Nullable: false),
            new("IpAddress", "character varying", 45, Nullable: false),
            new("UserAgent", "character varying", 300, Nullable: false),
            new("CorrelationId", "character varying", 100, Nullable: false),
            new("Instance", "character varying", 100, Nullable: false),
            new("OldValues", "jsonb"),
            new("NewValues", "jsonb"),
            new("Reason", "character varying", 200),
            new("Result", "character varying", 200, Nullable: false),
        ],
    };

    public static TheoryData<string> Tables => new(Expected.Keys);

    public static TheoryData<string, string> Columns
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var (table, columns) in Expected)
            {
                foreach (var column in columns)
                {
                    data.Add(table, column.Name);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Tables))]
    public async Task Table_has_exactly_the_model_columns(string table)
    {
        var actual = await ReadColumnsAsync(table);

        Assert.Equal(
            Expected[table].Select(column => column.Name).Order(),
            actual.Keys.Order());
    }

    [Theory]
    [MemberData(nameof(Columns))]
    public async Task Column_matches_the_model(string table, string columnName)
    {
        var expected = Expected[table].Single(column => column.Name == columnName);
        var actual = (await ReadColumnsAsync(table))[columnName];

        Assert.Equal(expected.DataType, actual.DataType);
        Assert.Equal(expected.MaxLength, actual.MaxLength);
        Assert.Equal(expected.Nullable, actual.Nullable);
        if (expected.Precision is not null)
        {
            Assert.Equal(expected.Precision, actual.Precision);
            Assert.Equal(expected.Scale, actual.Scale);
        }

        Assert.Equal(expected.IsIdentity, actual.IsIdentity);
        Assert.Equal(expected.Default, actual.Default);
    }

    private async Task<Dictionary<string, ExpectedColumn>> ReadColumnsAsync(string table)
    {
        const string sql = """
            SELECT column_name, data_type, character_maximum_length, is_nullable = 'YES',
                   column_default, numeric_precision, numeric_scale, is_identity = 'YES'
            FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = @table
            """;

        await using var connection = await fixture.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("table", table);

        var columns = new Dictionary<string, ExpectedColumn>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var name = reader.GetString(0);
            columns[name] = new ExpectedColumn(
                name,
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetInt32(2),
                reader.GetBoolean(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetInt32(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6),
                reader.GetBoolean(7));
        }

        return columns;
    }
}
