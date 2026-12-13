using System.Text;
using Catalog.Infrastructure.Csv;

namespace Catalog.IntegrationTests.Csv;

/// <summary>Lectura del CSV y sus columnas, sin base de datos (R34F, R27NF).</summary>
public class CsvReaderTests
{
    [Fact]
    public async Task Quotes_commas_line_breaks_bom_and_blank_lines_are_read()
    {
        var records = await ReadAsync("\uFEFFa,b\r\n\"x, \"\"y\"\"\",\"dos\nlíneas\"\r\n\r\n,\"\"\n");

        Assert.Equal([1, 2, 5], records.Select(record => record.Line));
        Assert.Equal(["a", "b"], records[0].Fields);
        Assert.Equal(["x, \"y\"", "dos\nlíneas"], records[1].Fields);
        Assert.Equal(["", ""], records[2].Fields);
    }

    [Theory]
    [InlineData("a\n\"sin cerrar")]
    [InlineData("a\n\"x\"y")]
    [InlineData("a\0b")]
    public async Task A_malformed_file_is_rejected(string content) =>
        await Assert.ThrowsAsync<CsvFormatException>(() => ReadAsync(content));

    [Fact]
    public async Task A_record_bigger_than_the_limit_is_rejected() =>
        await Assert.ThrowsAsync<CsvFormatException>(
            () => ReadAsync("\"" + new string('x', CsvReader.MaxRecordLength)));

    [Fact]
    public async Task A_file_that_is_not_utf8_is_rejected()
    {
        using var csv = new CsvReader(new MemoryStream([(byte)'a', 0xFF, 0xFE]));

        await Assert.ThrowsAsync<CsvFormatException>(async () => await csv.ReadAsync(CancellationToken.None));
    }

    [Theory]
    [InlineData("=1+1")]
    [InlineData("'=ya protegido")]
    [InlineData("-5")]
    [InlineData("'comillas'")]
    public void Restoring_a_protected_text_returns_the_original(string value) =>
        Assert.Equal(value, ProductCsv.Restore(ProductCsv.Protect(value)));

    [Theory]
    [InlineData("Servidor,1", null)]
    [InlineData(",1", "ProductName")]
    [InlineData("Servidor,x", "CategoryId")]
    [InlineData("Servidor,", "CategoryId")]
    public async Task Each_row_follows_the_rules_of_a_new_product(string row, string? field)
    {
        var records = await ReadAsync($"productname,CategoryId\n{row}");

        var parsed = ProductCsv.Parse(records[1], ProductCsv.Columns(records[0]), 2);

        Assert.Equal(field, parsed.Field);
        Assert.Equal(field is null, parsed.Message is null);
    }

    private static async Task<List<CsvRecord>> ReadAsync(string content)
    {
        using var csv = new CsvReader(new MemoryStream(Encoding.UTF8.GetBytes(content)));
        var records = new List<CsvRecord>();
        while (await csv.ReadAsync(CancellationToken.None) is { } record)
        {
            records.Add(record);
        }

        return records;
    }
}
