using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Catalog.Application.Audit;
using Catalog.Application.BulkLoads;
using Catalog.Application.Products;
using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Importación desde CSV: criterios de R34F, R30F y R45NF.</summary>
[Collection(PostgresCollection.Name)]
public class CsvImportTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    private const string Loads = "/api/products/bulk-loads";

    [Fact]
    public async Task Ten_thousand_valid_rows_are_imported_and_the_load_can_be_undone()
    {
        using var client = await CreateAdminClientAsync();
        var category = (await CreateCategoryAsync(client, "SERVIDORES")).CategoryId;

        var load = await ImportAndWaitAsync(client, Csv(10_000, row => $"Producto {row},{category}"));

        Assert.Equal(("CSV", "Completada", 10_000, 0), (load.Source, load.Status, load.Inserted, load.Failed));
        Assert.Equal(10_000L, await CountProductsAsync());
        var events = await client.GetFromJsonAsync<PagedResponse<AuditResponse>>("/api/audit?action=Importar");
        Assert.Single(events!.Items);
        (await client.DeleteAsync($"{Loads}/{load.BulkLoadId}?reason=prueba")).EnsureSuccessStatusCode();
        Assert.Equal(0L, await CountProductsAsync());
    }

    [Fact]
    public async Task An_invalid_row_is_reported_with_its_line_and_the_rest_are_saved()
    {
        using var client = await CreateAdminClientAsync();
        var category = (await CreateCategoryAsync(client, "SERVIDORES")).CategoryId;

        // La línea 1 es el encabezado.
        var load = await ImportAndWaitAsync(
            client,
            Csv(10_000, row => row == 7_341 ? $"{new string('x', 41)},{category}" : $"Producto {row},{category}"));

        Assert.Equal(("Completada", 9_999, 1), (load.Status, load.Inserted, load.Failed));
        var error = Assert.Single(load.Errors);
        Assert.Equal((7_342, "ProductName"), (error.Position, error.Field));
        Assert.Equal(9_999L, await CountProductsAsync());
    }

    [Fact]
    public async Task Unknown_category_or_supplier_reject_only_their_row()
    {
        using var client = await CreateAdminClientAsync();
        var category = (await CreateCategoryAsync(client, "SERVIDORES")).CategoryId;
        var content = "ProductName,CategoryId,SupplierId,QuantityPerUnit,UnitPrice\n"
            + $"Bien,{category},,,10.50\nSin categoria,999,,,\nSin proveedor,{category},999,,\n";

        var load = await ImportAndWaitAsync(client, content);

        Assert.Equal(("Completada", 1, 2), (load.Status, load.Inserted, load.Failed));
        Assert.Equal([3, 4], load.Errors.Select(error => error.Position));
    }

    [Theory]
    [InlineData("datos.csv", "ProductName\nx\n")]
    [InlineData("datos.csv", "ProductName,CategoryId\n")]
    [InlineData("datos.csv", "PK\u0003\u0004\0\0")]
    [InlineData("datos.txt", "ProductName,CategoryId\nx,1\n")]
    public async Task A_file_that_does_not_serve_answers_400_without_a_load(string name, string content)
    {
        using var client = await CreateAdminClientAsync();

        var response = await ImportAsync(client, content, name);

        AssertProblem(HttpStatusCode.BadRequest, response);
        Assert.Equal(0, (await client.GetFromJsonAsync<BulkLoadListResponse>(Loads))!.TotalCount);
        Assert.Empty(Directory.Exists(Factory.ImportDirectory) ? Directory.GetFiles(Factory.ImportDirectory) : []);
    }

    [Fact]
    public async Task Importing_without_a_token_answers_401()
    {
        using var client = Factory.CreateClient();

        AssertProblem(HttpStatusCode.Unauthorized, await ImportAsync(client, "ProductName,CategoryId\nx,1\n"));
    }

    private static string Csv(int rows, Func<int, string> row) =>
        "ProductName,CategoryId\n" + string.Join('\n', Enumerable.Range(1, rows).Select(row));

    private static async Task<HttpResponseMessage> ImportAsync(
        HttpClient client,
        string content,
        string name = "datos.csv")
    {
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        using var form = new MultipartFormDataContent { { file, "file", name } };

        return await client.PostAsync($"{Loads}/import", form);
    }

    private static async Task<BulkLoadResponse> ImportAndWaitAsync(HttpClient client, string content)
    {
        var response = await ImportAsync(client, content);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var load = (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!;

        var stopwatch = Stopwatch.StartNew();
        while (load.Status is "Pendiente" or "EnProceso")
        {
            Assert.True(stopwatch.Elapsed < TimeSpan.FromMinutes(2), "La importación no terminó.");
            await Task.Delay(100);
            load = (await client.GetFromJsonAsync<BulkLoadResponse>($"{Loads}/{load.BulkLoadId}"))!;
        }

        return load;
    }

    private async Task<long> CountProductsAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT count(*) FROM \"Products\"", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }
}
