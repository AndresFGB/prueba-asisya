using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Catalog.Application.BulkLoads;
using Catalog.IntegrationTests.Infrastructure;
using Npgsql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Contrato de los dos endpoints de cargas masivas (R05F, R06F, R28F, R40F).</summary>
[Collection(PostgresCollection.Name)]
public class BulkLoadApiTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    private static readonly string[] ContractProperties =
    [
        "bulkLoadId",
        "status",
        "source",
        "requested",
        "batchSize",
        "totalBatches",
        "confirmedBatches",
        "inserted",
        "target",
        "cancelRequested",
        "resumeCount",
        "failed",
        "errors",
        "processedBy",
        "requestedBy",
        "requestedAt",
        "startedAt",
        "finishedAt",
    ];

    [Fact]
    public async Task Generate_accepts_10001_in_under_a_second_and_returns_the_pending_load()
    {
        using var client = await CreateAdminClientAsync();
        await CreateRequiredCategoriesAsync(client);

        var stopwatch = Stopwatch.StartNew();
        var response = await client.PostAsJsonAsync("/api/products/bulk-loads/generate", new { count = 10_001 });
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(1), $"Tardó {stopwatch.Elapsed}.");
        var load = (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!;
        Assert.EndsWith(
            $"/api/products/bulk-loads/{load.BulkLoadId}",
            response.Headers.Location!.ToString(),
            StringComparison.Ordinal);
        Assert.Equal("Pendiente", load.Status);
        Assert.Equal(10_001, load.Requested);
        Assert.Equal(5_000, load.BatchSize);
        Assert.Equal(3, load.TotalBatches);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100_001)]
    [InlineData("abc")]
    public async Task Invalid_count_answers_400_and_saves_nothing(object count)
    {
        using var client = await CreateAdminClientAsync();
        await CreateRequiredCategoriesAsync(client);

        var response = await client.PostAsJsonAsync("/api/products/bulk-loads/generate", new { count });

        AssertProblem(HttpStatusCode.BadRequest, response);
        Assert.Equal(0, await CountBulkLoadsAsync());
    }

    [Fact]
    public async Task Empty_body_answers_400_and_saves_nothing()
    {
        using var client = await CreateAdminClientAsync();
        await CreateRequiredCategoriesAsync(client);

        var response = await client.PostAsJsonAsync("/api/products/bulk-loads/generate", new { });

        AssertProblem(HttpStatusCode.BadRequest, response);
        Assert.Equal(0, await CountBulkLoadsAsync());
    }

    [Fact]
    public async Task Missing_cloud_answers_409_and_saves_nothing()
    {
        using var client = await CreateAdminClientAsync();
        await CreateCategoryAsync(client, "SERVIDORES");

        var response = await client.PostAsJsonAsync("/api/products/bulk-loads/generate", new { count = 10 });

        AssertProblem(HttpStatusCode.Conflict, response);
        Assert.Equal(0, await CountBulkLoadsAsync());
    }

    [Fact]
    public async Task Product_alias_answers_202_with_the_same_shape()
    {
        using var client = await CreateAdminClientAsync();
        await CreateRequiredCategoriesAsync(client);

        var response = await client.PostAsJsonAsync("/api/Product", new { count = 10 });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var load = (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!;
        Assert.Equal("Pendiente", load.Status);
        Assert.Equal(10, load.Requested);
        Assert.Equal(1, load.TotalBatches);
    }

    [Fact]
    public async Task Get_returns_the_created_load()
    {
        using var client = await CreateAdminClientAsync();
        await CreateRequiredCategoriesAsync(client);
        var created = await client.PostAsJsonAsync("/api/products/bulk-loads/generate", new { count = 10 });
        var load = (await created.Content.ReadFromJsonAsync<BulkLoadResponse>())!;

        var response = await client.GetAsync($"/api/products/bulk-loads/{load.BulkLoadId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var found = (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!;
        Assert.Equal(load.BulkLoadId, found.BulkLoadId);
    }

    [Fact]
    public async Task Get_of_an_unknown_id_answers_404()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync("/api/products/bulk-loads/999999");

        AssertProblem(HttpStatusCode.NotFound, response);
    }

    [Theory]
    [InlineData("POST", "/api/products/bulk-loads/generate")]
    [InlineData("POST", "/api/Product")]
    [InlineData("GET", "/api/products/bulk-loads/1")]
    public async Task Routes_without_token_answer_401(string method, string path)
    {
        using var client = Factory.CreateClient();

        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method == "POST")
        {
            request.Content = JsonContent.Create(new { count = 10 });
        }

        var response = await client.SendAsync(request);

        AssertProblem(HttpStatusCode.Unauthorized, response);
    }

    [Fact]
    public async Task Json_has_exactly_the_contract_properties_in_camel_case()
    {
        using var client = await CreateAdminClientAsync();
        await CreateRequiredCategoriesAsync(client);
        var created = await client.PostAsJsonAsync("/api/products/bulk-loads/generate", new { count = 10 });
        var load = (await created.Content.ReadFromJsonAsync<BulkLoadResponse>())!;

        using var createDocument = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        AssertContractProperties(createDocument.RootElement);

        var found = await client.GetAsync($"/api/products/bulk-loads/{load.BulkLoadId}");
        using var getDocument = JsonDocument.Parse(await found.Content.ReadAsStringAsync());
        AssertContractProperties(getDocument.RootElement);
    }

    protected static async Task CreateRequiredCategoriesAsync(HttpClient client)
    {
        await CreateCategoryAsync(client, "SERVIDORES");
        await CreateCategoryAsync(client, "CLOUD");
    }

    protected async Task<long> CountBulkLoadsAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT count(*) FROM \"BulkLoads\"", connection);

        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static void AssertContractProperties(JsonElement json)
    {
        Assert.Equal(
            ContractProperties.Order(StringComparer.Ordinal),
            json.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
    }
}
