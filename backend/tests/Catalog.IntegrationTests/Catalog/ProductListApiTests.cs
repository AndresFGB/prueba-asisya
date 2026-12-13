using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Products;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;
using Npgsql;
using NpgsqlTypes;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Listado paginado por la API (R07F–R10F, R36F; contrato del SRS 0.6).</summary>
[Collection(PostgresCollection.Name)]
public class ProductListApiTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    [Fact]
    public async Task Second_page_returns_records_21_to_40_and_the_totals()
    {
        var ids = await SeedAsync(
            [.. Enumerable.Range(1, 45).Select(index => ($"Producto {index:00}", (decimal?)index, (int?)null))]);
        using var client = Factory.CreateClient();

        var page = await ReadPageAsync(client, "?page=2&pageSize=20");

        Assert.Equal((2, 20, 45, 3), (page.Page, page.PageSize, page.TotalCount, page.TotalPages));
        Assert.Equal(ids.Skip(20).Take(20), page.Items.Select(item => item.ProductId));
    }

    [Fact]
    public async Task Defaults_are_page_one_and_size_twenty()
    {
        var ids = await SeedAsync(
            [.. Enumerable.Range(1, 45).Select(index => ($"Producto {index:00}", (decimal?)index, (int?)null))]);
        using var client = Factory.CreateClient();

        var page = await ReadPageAsync(client, string.Empty);

        Assert.Equal((1, 20, 45, 3), (page.Page, page.PageSize, page.TotalCount, page.TotalPages));
        Assert.Equal(ids.Take(20), page.Items.Select(item => item.ProductId));
    }

    [Fact]
    public async Task Page_beyond_the_end_is_empty_and_keeps_the_total()
    {
        await SeedAsync(
            [.. Enumerable.Range(1, 45).Select(index => ($"Producto {index:00}", (decimal?)index, (int?)null))]);
        using var client = Factory.CreateClient();

        var page = await ReadPageAsync(client, "?page=10&pageSize=20");

        Assert.Equal((10, 20, 45, 3), (page.Page, page.PageSize, page.TotalCount, page.TotalPages));
        Assert.Empty(page.Items);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=-1")]
    [InlineData("page=abc")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=-1")]
    [InlineData("pageSize=abc")]
    [InlineData("pageSize=101")]
    [InlineData("minPrice=-1")]
    [InlineData("maxPrice=-1")]
    [InlineData("minPrice=abc")]
    [InlineData("minPrice=500&maxPrice=100")]
    [InlineData("sortBy=id")]
    [InlineData("sortBy=ProductName%3B%20DROP%20TABLE%20%22Products%22")]
    [InlineData("sortDirection=up")]
    public async Task Invalid_parameters_answer_400(string query)
    {
        using var client = Factory.CreateClient();

        AssertProblem(HttpStatusCode.BadRequest, await client.GetAsync($"/api/products?{query}"));
    }

    [Fact]
    public async Task Configured_maximum_page_size_is_enforced()
    {
        await using var factory = new ApiFactory(ConnectionString) { MaxPageSize = 50 };
        using var client = factory.CreateClient();

        AssertProblem(HttpStatusCode.BadRequest, await client.GetAsync("/api/products?pageSize=51"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/products?pageSize=50")).StatusCode);
    }

    [Fact]
    public async Task Category_filter_matches_the_rows_in_the_database()
    {
        using var admin = await CreateAdminClientAsync();
        var servers = await CreateCategoryAsync(admin, "SERVIDORES");
        var cloud = await CreateCategoryAsync(admin, "CLOUD");
        await SeedAsync(
            [.. Enumerable.Range(1, 10).Select(index => ($"Servidor {index}", (decimal?)index, (int?)servers.CategoryId))]);
        await SeedAsync(
            [.. Enumerable.Range(1, 5).Select(index => ($"Nube {index}", (decimal?)index, (int?)cloud.CategoryId))]);
        using var client = Factory.CreateClient();

        var page = await ReadPageAsync(client, $"?categoryId={servers.CategoryId}&pageSize=100");

        Assert.Equal(10, page.TotalCount);
        Assert.Equal(1, page.TotalPages);
        Assert.All(page.Items, item => Assert.Equal(servers.CategoryId, item.CategoryId));
        Assert.All(page.Items, item => Assert.Equal("SERVIDORES", item.CategoryName));
        Assert.Equal(10L, await CountAsync($"\"CategoryId\" = {servers.CategoryId}"));
    }

    [Fact]
    public async Task Unknown_category_returns_an_empty_page()
    {
        await SeedAsync(("Servidor", 100m, null));
        using var client = Factory.CreateClient();

        var page = await ReadPageAsync(client, "?categoryId=999999");

        Assert.Equal(0, page.TotalCount);
        Assert.Empty(page.Items);
    }

    [Theory]
    [InlineData("?minPrice=100&maxPrice=500&pageSize=100", "100,250,500")]
    [InlineData("?minPrice=100&pageSize=100", "100,250,500,501")]
    [InlineData("?maxPrice=500&pageSize=100", "99,100,250,500")]
    public async Task Price_range_is_inclusive_and_each_end_works_alone(string query, string expected)
    {
        await SeedAsync(
            ("Barato", 99m, null),
            ("Cien", 100m, null),
            ("Medio", 250m, null),
            ("Quinientos", 500m, null),
            ("Caro", 501m, null),
            ("Sin precio", null, null));
        using var client = Factory.CreateClient();

        var page = await ReadPageAsync(client, query);

        Assert.Equal(
            expected.Split(',').Select(value => decimal.Parse(value, CultureInfo.InvariantCulture)),
            page.Items.Select(item => item.UnitPrice!.Value));
    }

    [Theory]
    [InlineData("serv")]
    [InlineData("SERV")]
    [InlineData("SeRv")]
    public async Task Search_is_partial_and_case_insensitive(string search)
    {
        await SeedAsync(
            ("Servidor Rack 2U", 10m, null),
            ("SERVICIO cloud", 20m, null),
            ("Switch", 30m, null));
        using var client = Factory.CreateClient();

        var page = await ReadPageAsync(client, $"?search={Uri.EscapeDataString(search)}");

        Assert.Equal(2, page.TotalCount);
        Assert.Equal(["Servidor Rack 2U", "SERVICIO cloud"], page.Items.Select(item => item.ProductName));
    }

    [Theory]
    [InlineData("0%", "Disco 100%")]
    [InlineData("_", "Disco_especial")]
    public async Task Wildcards_of_the_search_are_literal(string search, string expected)
    {
        await SeedAsync(
            ("Disco 100%", 10m, null),
            ("Disco 1000", 20m, null),
            ("Disco_especial", 30m, null));
        using var client = Factory.CreateClient();

        var page = await ReadPageAsync(client, $"?search={Uri.EscapeDataString(search)}");

        Assert.Equal([expected], page.Items.Select(item => item.ProductName));
    }

    [Theory]
    [InlineData("O'Brien")]
    [InlineData("\"comillas\"")]
    [InlineData("\\")]
    [InlineData("Lápiz")]
    [InlineData("!@#$%^&*()")]
    [InlineData("' OR 1=1 --")]
    public async Task Special_characters_never_answer_500(string search)
    {
        await SeedAsync(("Servidor", 10m, null));
        using var client = Factory.CreateClient();

        var response = await client.GetAsync($"/api/products?search={Uri.EscapeDataString(search)}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, (await response.Content.ReadFromJsonAsync<PagedResponse<ProductResponse>>())!.TotalCount);
    }

    [Theory]
    [InlineData("price", "asc")]
    [InlineData("price", "desc")]
    [InlineData("name", "asc")]
    [InlineData("name", "desc")]
    public async Task Walking_every_page_returns_each_product_exactly_once(string sortBy, string sortDirection)
    {
        string[] names = ["Alfa", "Alfa", "Beta", "Beta", "Gamma", "Gamma", "Delta", "Delta", "Epsilon", "Epsilon", "Zeta", "Zeta"];
        decimal?[] prices = [10, 10, 20, 20, 30, 30, 40, 40, 50, 50, null, null];
        var ids = await SeedAsync(
            [.. names.Select((name, index) => (name, prices[index], (int?)null))]);
        using var client = Factory.CreateClient();

        var first = await ReadPageAsync(client, $"?sortBy={sortBy}&sortDirection={sortDirection}&pageSize=5");
        Assert.Equal((12, 3), (first.TotalCount, first.TotalPages));

        var all = new List<ProductResponse>();
        for (var pageNumber = 1; pageNumber <= first.TotalPages; pageNumber++)
        {
            var page = await ReadPageAsync(
                client,
                $"?sortBy={sortBy}&sortDirection={sortDirection}&pageSize=5&page={pageNumber}");
            Assert.Equal(pageNumber, page.Page);
            all.AddRange(page.Items);
        }

        Assert.Equal(ids.Order(), all.Select(item => item.ProductId).Order());
        Assert.Equal(all.Count, all.Select(item => item.ProductId).Distinct().Count());

        var ascending = sortDirection == "asc";
        var expected = sortBy == "price"
            ? ascending
                ? all.OrderBy(item => item.UnitPrice is null).ThenBy(item => item.UnitPrice).ThenBy(item => item.ProductId)
                : all.OrderByDescending(item => item.UnitPrice is null).ThenByDescending(item => item.UnitPrice)
                    .ThenByDescending(item => item.ProductId)
            : ascending
                ? all.OrderBy(item => item.ProductName, StringComparer.Ordinal).ThenBy(item => item.ProductId)
                : all.OrderByDescending(item => item.ProductName, StringComparer.Ordinal)
                    .ThenByDescending(item => item.ProductId);

        Assert.Equal(expected, all);
        if (sortBy == "price")
        {
            var nulls = ascending ? all.TakeLast(2) : all.Take(2);
            Assert.All(nulls, item => Assert.Null(item.UnitPrice));
        }
    }

    [Fact]
    public async Task Search_injection_is_literal_text_and_changes_nothing()
    {
        await SeedAsync(("Servidor", 100m, null), ("Switch", 200m, null));
        var before = await CountAsync("TRUE");
        using var client = Factory.CreateClient();

        var page = await ReadPageAsync(client, $"?search={Uri.EscapeDataString("' OR 1=1 --")}");

        Assert.Equal(0, page.TotalCount);
        Assert.Empty(page.Items);
        Assert.Equal(before, await CountAsync("TRUE"));
    }

    [Fact]
    public async Task Sort_injection_answers_400_and_keeps_the_table()
    {
        await SeedAsync(("Servidor", 100m, null), ("Switch", 200m, null), ("Nube", 300m, null));
        using var client = Factory.CreateClient();

        AssertProblem(
            HttpStatusCode.BadRequest,
            await client.GetAsync($"/api/products?sortBy={Uri.EscapeDataString("ProductName; DROP TABLE \"Products\"")}"));

        Assert.Equal(3L, await CountAsync("TRUE"));
    }

    [Fact]
    public async Task List_without_token_answers_200()
    {
        using var client = Factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/products")).StatusCode);
    }

    private async Task<long> CountAsync(string condition)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM \"Products\" WHERE {condition}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private async Task<IReadOnlyList<int>> SeedAsync(
        params (string Name, decimal? Price, int? CategoryId)[] products)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        var ids = new List<int>();
        foreach (var (name, price, categoryId) in products)
        {
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO "Products" ("ProductName", "UnitPrice", "CategoryId")
                VALUES (@name, @price, @categoryId)
                RETURNING "ProductId"
                """, connection);
            command.Parameters.AddWithValue("name", NpgsqlDbType.Varchar, name);
            command.Parameters.AddWithValue("price", NpgsqlDbType.Numeric, (object?)price ?? DBNull.Value);
            command.Parameters.AddWithValue("categoryId", NpgsqlDbType.Integer, (object?)categoryId ?? DBNull.Value);
            ids.Add((int)(await command.ExecuteScalarAsync())!);
        }

        return ids;
    }

    private static async Task<PagedResponse<ProductResponse>> ReadPageAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync($"/api/products{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PagedResponse<ProductResponse>>())!;
    }
}
