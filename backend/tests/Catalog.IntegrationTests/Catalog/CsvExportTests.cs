using System.Net;
using System.Net.Http.Json;
using System.Text;
using Catalog.Application.Products;
using Catalog.Infrastructure.Csv;
using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Exportación a CSV: criterios de R35F.</summary>
[Collection(PostgresCollection.Name)]
public class CsvExportTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    private const string Export = "/api/products/export";

    [Fact]
    public async Task A_hundred_thousand_products_give_a_hundred_thousand_and_one_lines()
    {
        using var client = await CreateAdminClientAsync();
        var servers = (await CreateCategoryAsync(client, "SERVIDORES")).CategoryId;
        var cloud = (await CreateCategoryAsync(client, "CLOUD")).CategoryId;
        await InsertAsync(servers, 60_000);
        await InsertAsync(cloud, 40_000);

        var all = await ReadAsync(client, Export);
        var onlyServers = await ReadAsync(client, $"{Export}?categoryId={servers}&page=2&pageSize=5");

        Assert.Equal(100_001, all.Count);
        Assert.StartsWith("ProductId,ProductName,CategoryId,", all[0], StringComparison.Ordinal);
        Assert.Equal(60_001, onlyServers.Count);
        Assert.All(onlyServers.Skip(1), line => Assert.Contains(",SERVIDORES,", line, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Exported_texts_are_quoted_and_can_be_imported_again()
    {
        using var client = await CreateAdminClientAsync();
        var category = (await CreateCategoryAsync(client, "SERVIDORES")).CategoryId;
        const string Name = "=1+1, \"con comillas\"";
        (await client.PostAsJsonAsync(
            "/api/products",
            new ProductRequest { ProductName = Name, CategoryId = category, UnitPrice = 10.5m }))
            .EnsureSuccessStatusCode();

        var response = await client.GetAsync(Export);

        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("productos.csv", response.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        using var csv = new CsvReader(await response.Content.ReadAsStreamAsync());
        var columns = ProductCsv.Columns((await csv.ReadAsync(CancellationToken.None))!);
        var row = (await csv.ReadAsync(CancellationToken.None))!;
        Assert.Equal($"'{Name}", row.Fields[columns[ProductCsv.ProductName]]);
        var parsed = ProductCsv.Parse(row, columns, columns.Count);
        Assert.Null(parsed.Message);
        Assert.Equal((Name, category, 10.5m), (parsed.Request.ProductName, parsed.Request.CategoryId, parsed.Request.UnitPrice));
    }

    [Fact]
    public async Task Exporting_needs_a_token_and_valid_filters()
    {
        using var anonymous = Factory.CreateClient();
        using var client = await CreateAdminClientAsync();

        AssertProblem(HttpStatusCode.Unauthorized, await anonymous.GetAsync(Export));
        AssertProblem(HttpStatusCode.BadRequest, await client.GetAsync($"{Export}?minPrice=-1"));
    }

    private static async Task<List<string>> ReadAsync(HttpClient client, string url)
    {
        using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(), Encoding.UTF8);
        var lines = new List<string>();
        while (await reader.ReadLineAsync() is { } line)
        {
            lines.Add(line);
        }

        return lines;
    }

    private async Task InsertAsync(int categoryId, int count)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "INSERT INTO \"Products\" (\"ProductName\", \"CategoryId\") "
            + "SELECT 'Producto ' || n, @category FROM generate_series(1, @count) AS n",
            connection);
        command.Parameters.AddWithValue("category", categoryId);
        command.Parameters.AddWithValue("count", count);
        await command.ExecuteNonQueryAsync();
    }
}
