using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Catalog.Application.Categories;
using Catalog.Application.Products;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Caché de detalle y categorías con expiración e invalidación (R36NF, AD-08, diseño D5).</summary>
[Collection(PostgresCollection.Name)]
public class CacheTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    [Fact]
    public async Task Product_detail_is_served_from_cache_before_expiring()
    {
        using var admin = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(admin, "SERVIDORES");
        var product = await CreateProductAsync(admin, category.CategoryId, "Servidor original");
        using var anonymous = Factory.CreateClient();
        var url = $"/api/products/{product.ProductId}";

        Assert.Equal("Servidor original", (await anonymous.GetFromJsonAsync<ProductResponse>(url))!.ProductName);

        await ExecuteAsync(
            "UPDATE \"Products\" SET \"ProductName\" = @name WHERE \"ProductId\" = @id",
            ("name", "Cambiado por SQL"),
            ("id", product.ProductId));

        Assert.Equal("Servidor original", (await anonymous.GetFromJsonAsync<ProductResponse>(url))!.ProductName);
        Assert.Equal(
            "Cambiado por SQL",
            await ScalarAsync<string>(
                "SELECT \"ProductName\" FROM \"Products\" WHERE \"ProductId\" = @id",
                ("id", product.ProductId)));
        Assert.Contains(
            Factory.Logs,
            line => line.Contains($"Caché: acierto para product:{product.ProductId}.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Product_detail_is_read_again_after_the_configured_expiration()
    {
        var clock = new FakeClock();
        await using var expiring = new ApiFactory(ConnectionString)
        {
            ConfigureExtraServices = services => services.Configure<MemoryCacheOptions>(options => options.Clock = clock),
        };
        using var admin = expiring.CreateClient();
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            (await expiring.LoginAsync(admin)).AccessToken);
        var category = await CreateCategoryAsync(admin, "CLOUD");
        var product = await CreateProductAsync(admin, category.CategoryId, "Antes");
        using var anonymous = expiring.CreateClient();
        var url = $"/api/products/{product.ProductId}";

        Assert.Equal("Antes", (await anonymous.GetFromJsonAsync<ProductResponse>(url))!.ProductName);

        await ExecuteAsync(
            "UPDATE \"Products\" SET \"ProductName\" = @name WHERE \"ProductId\" = @id",
            ("name", "Después"),
            ("id", product.ProductId));

        var duration = TimeSpan.FromSeconds(expiring.CacheDurationSeconds);
        clock.Advance(duration - TimeSpan.FromSeconds(1));
        Assert.Equal("Antes", (await anonymous.GetFromJsonAsync<ProductResponse>(url))!.ProductName);

        clock.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal("Después", (await anonymous.GetFromJsonAsync<ProductResponse>(url))!.ProductName);
    }

    [Fact]
    public async Task Unknown_product_is_not_cached_and_a_later_insert_is_visible()
    {
        using var admin = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(admin, "CLOUD");
        var product = await CreateProductAsync(admin, category.CategoryId, "Efímero");
        await ExecuteAsync(
            "DELETE FROM \"Products\" WHERE \"ProductId\" = @id",
            ("id", product.ProductId));
        using var anonymous = Factory.CreateClient();
        var url = $"/api/products/{product.ProductId}";

        AssertProblem(HttpStatusCode.NotFound, await anonymous.GetAsync(url));

        await ExecuteAsync(
            """
            INSERT INTO "Products" ("ProductId", "ProductName", "CategoryId")
            OVERRIDING SYSTEM VALUE
            VALUES (@id, @name, @categoryId)
            """,
            ("id", product.ProductId),
            ("name", "Resucitado"),
            ("categoryId", category.CategoryId));

        Assert.Equal("Resucitado", (await anonymous.GetFromJsonAsync<ProductResponse>(url))!.ProductName);
    }

    [Fact]
    public async Task Update_through_the_api_invalidates_the_cached_detail()
    {
        using var admin = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(admin, "CLOUD");
        var product = await CreateProductAsync(admin, category.CategoryId, "Antes");
        var url = $"/api/products/{product.ProductId}";

        Assert.Equal("Antes", (await admin.GetFromJsonAsync<ProductResponse>(url))!.ProductName);

        var updated = await admin.PutAsJsonAsync(
            url,
            new UpdateProductRequest
            {
                ProductName = "Actualizado",
                CategoryId = category.CategoryId,
                Version = product.Version,
            });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        Assert.Equal("Actualizado", (await admin.GetFromJsonAsync<ProductResponse>(url))!.ProductName);
    }

    [Fact]
    public async Task Delete_through_the_api_invalidates_the_cached_detail()
    {
        using var admin = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(admin, "CLOUD");
        var product = await CreateProductAsync(admin, category.CategoryId, "Temporal");
        var url = $"/api/products/{product.ProductId}";

        Assert.Equal("Temporal", (await admin.GetFromJsonAsync<ProductResponse>(url))!.ProductName);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{url}?reason=prueba")).StatusCode);

        AssertProblem(HttpStatusCode.NotFound, await admin.GetAsync(url));
    }

    [Fact]
    public async Task Category_list_is_cached_and_creating_a_category_invalidates_it()
    {
        using var admin = await CreateAdminClientAsync();
        await CreateCategoryAsync(admin, "CLOUD");

        Assert.Single((await admin.GetFromJsonAsync<List<CategoryResponse>>("/api/categories"))!);

        await ExecuteAsync(
            "INSERT INTO \"Categories\" (\"CategoryName\") VALUES ('POR SQL')");

        var cached = (await admin.GetFromJsonAsync<List<CategoryResponse>>("/api/categories"))!;
        Assert.Single(cached);
        Assert.DoesNotContain(cached, category => category.CategoryName == "POR SQL");
        Assert.Contains(
            Factory.Logs,
            line => line.Contains("Caché: acierto para categories.", StringComparison.Ordinal));

        await CreateCategoryAsync(admin, "NUEVA");

        var refreshed = (await admin.GetFromJsonAsync<List<CategoryResponse>>("/api/categories"))!;
        Assert.Equal(3, refreshed.Count);
        Assert.Contains(refreshed, category => category.CategoryName == "POR SQL");
        Assert.Contains(refreshed, category => category.CategoryName == "NUEVA");
    }

    [Fact]
    public async Task Only_a_signed_in_client_can_skip_the_cache()
    {
        using var admin = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(admin, "CLOUD");
        var product = await CreateProductAsync(admin, category.CategoryId, "Antes");
        using var anonymous = Factory.CreateClient();
        var url = $"/api/products/{product.ProductId}";
        await anonymous.GetAsync(url);
        await anonymous.GetAsync("/api/categories");
        await ExecuteAsync("UPDATE \"Products\" SET \"ProductName\" = 'Después'");
        await ExecuteAsync("UPDATE \"Categories\" SET \"CategoryName\" = 'NUBE'");

        var noCache = new CacheControlHeaderValue { NoCache = true };
        anonymous.DefaultRequestHeaders.CacheControl = noCache;
        Assert.Equal("Antes", (await anonymous.GetFromJsonAsync<ProductResponse>(url))!.ProductName);

        admin.DefaultRequestHeaders.CacheControl = noCache;
        Assert.Equal("Después", (await admin.GetFromJsonAsync<ProductResponse>(url))!.ProductName);
        Assert.Equal(
            "NUBE",
            Assert.Single((await admin.GetFromJsonAsync<List<CategoryResponse>>("/api/categories"))!).CategoryName);
    }

    [Fact]
    public async Task Product_list_is_not_cached()
    {
        using var admin = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(admin, "CLOUD");
        using var anonymous = Factory.CreateClient();

        Assert.Empty((await anonymous.GetFromJsonAsync<PagedResponse<ProductResponse>>("/api/products"))!.Items);

        var product = await CreateProductAsync(admin, category.CategoryId, "Recién creado");

        var page = (await anonymous.GetFromJsonAsync<PagedResponse<ProductResponse>>("/api/products"))!;
        Assert.Equal(1, page.TotalCount);
        Assert.Contains(page.Items, item => item.ProductId == product.ProductId);
    }

    private static async Task<ProductResponse> CreateProductAsync(
        HttpClient client,
        int categoryId,
        string name)
    {
        var response = await client.PostAsJsonAsync(
            "/api/products",
            new ProductRequest { ProductName = name, CategoryId = categoryId });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProductResponse>())!;
    }

    private async Task ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }

    private async Task<T> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return (T)(await command.ExecuteScalarAsync())!;
    }
}
