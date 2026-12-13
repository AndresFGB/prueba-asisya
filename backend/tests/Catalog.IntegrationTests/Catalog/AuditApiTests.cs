using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Audit;
using Catalog.Application.Auth;
using Catalog.Application.BulkLoads;
using Catalog.Application.Common;
using Catalog.Application.Products;
using Catalog.Domain.Entities;
using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Criterios de R22F–R27F, R29NF, R07I y R08I.</summary>
[Collection(PostgresCollection.Name)]
public class AuditApiTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    [Fact]
    public async Task Every_product_and_category_write_leaves_one_complete_event()
    {
        using var client = await CreateAdminClientAsync();
        client.DefaultRequestHeaders.Add("User-Agent", "pruebas/1.0");
        var category = await CreateCategoryAsync(client, "SERVIDORES");
        var product = await CreateProductAsync(client, category.CategoryId, 100m);
        var url = $"/api/products/{product}";

        (await client.PutAsJsonAsync($"{url}?reason=ajuste", await UpdateAsync(client, url, category.CategoryId, 150m)))
            .EnsureSuccessStatusCode();
        (await client.PutAsJsonAsync(url, await UpdateAsync(client, url, category.CategoryId, 150m)))
            .EnsureSuccessStatusCode();
        (await client.DeleteAsync($"{url}?reason=obsoleto")).EnsureSuccessStatusCode();

        var events = (await AuditAsync(client, string.Empty)).Where(e => e.Action != "IniciarSesión").Reverse().ToList();
        Assert.Equal(["Crear", "Crear", "Actualizar", "Actualizar", "Eliminar"], events.Select(e => e.Action));
        Assert.All(events, e =>
        {
            Assert.Equal("admin", e.UserName);
            Assert.NotNull(e.UserId);
            Assert.NotEmpty(e.EntityId);
            Assert.Equal("pruebas/1.0", e.UserAgent);
            Assert.NotEmpty(e.IpAddress);
            Assert.NotEmpty(e.CorrelationId);
            Assert.Equal("test-replica", e.Instance);
            Assert.Equal("Éxito", e.Result);
        });

        var (update, silent, delete) = (events[2], events[3], events[4]);
        Assert.Equal(100m, update.OldValues!.Value.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(150m, update.NewValues!.Value.GetProperty("unitPrice").GetDecimal());
        Assert.Equal("ajuste", update.Reason);
        Assert.Null(silent.Reason);
        Assert.Equal("obsoleto", delete.Reason);
        Assert.Equal(150m, delete.OldValues!.Value.GetProperty("unitPrice").GetDecimal());
        Assert.Null(delete.NewValues);

        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
        var deletions = await AuditAsync(client, $"?action=Eliminar&from={today}&to={today}");
        Assert.Equal(delete.AuditId, Assert.Single(deletions).AuditId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?reason=")]
    [InlineData("?reason=%20%20")]
    [InlineData("?reason=a%00b")]
    public async Task Delete_without_a_reason_answers_400_and_keeps_the_product(string query)
    {
        using var client = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(client, "SERVIDORES");
        var product = await CreateProductAsync(client, category.CategoryId, 1m);

        AssertProblem(HttpStatusCode.BadRequest, await client.DeleteAsync($"/api/products/{product}{query}"));

        (await client.GetAsync($"/api/products/{product}")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Logins_are_recorded_without_the_password()
    {
        using var anonymous = Factory.CreateClient();
        await anonymous.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { UserName = "admin", Password = "clave-equivocada" });
        using var client = await CreateAdminClientAsync();

        var logins = await AuditAsync(client, "?action=IniciarSesión&entityType=Sesión");

        Assert.Equal(2, logins.Count);
        Assert.Equal("Éxito", logins[0].Result);
        Assert.NotNull(logins[0].UserId);
        Assert.StartsWith("Fallo", logins[1].Result);
        Assert.Null(logins[1].UserId);
        Assert.Equal(
            0,
            await ScalarAsync(
                $"""
                SELECT count(*) FROM "AuditLogs" AS a
                WHERE a::text LIKE '%clave-equivocada%' OR a::text LIKE '%{Factory.Password}%'
                """));
    }

    [Fact]
    public async Task A_load_leaves_one_event_and_its_products_have_author_and_position()
    {
        using var client = await CreateAdminClientAsync();
        await CreateCategoryAsync(client, "SERVIDORES");
        await CreateCategoryAsync(client, "CLOUD");

        var response = await client.PostAsJsonAsync("/api/products/bulk-loads/generate", new { count = 12_000 });
        var id = (await response.Content.ReadFromJsonAsync<BulkLoadResponse>())!.BulkLoadId;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        string status;
        do
        {
            await Task.Delay(100, timeout.Token);
            status = (await client.GetFromJsonAsync<BulkLoadResponse>($"/api/products/bulk-loads/{id}"))!.Status;
        }
        while (status is "Pendiente" or "EnProceso");

        Assert.Equal("Completada", status);
        var load = Assert.Single(await AuditAsync(client, "?entityType=Carga"));
        Assert.Equal(("Generar", id.ToString()), (load.Action, load.EntityId));
        Assert.Equal(
            12_000,
            await ScalarAsync(
                """
                SELECT count(DISTINCT "LoadPosition") FROM "Products"
                WHERE "CreatedBy" IS NOT NULL AND "CreatedAt" IS NOT NULL
                  AND "LoadPosition" BETWEEN 1 AND 12000
                """));
    }

    [Fact]
    public async Task An_error_after_writing_leaves_only_the_failure_event()
    {
        await using var factory = new ApiFactory(ConnectionString)
        {
            ConfigureExtraServices = services => services.AddScoped<IProductRepository>(
                provider => new FailingAfterAdd(
                    ActivatorUtilities.CreateInstance<global::Catalog.Infrastructure.Persistence.ProductRepository>(
                        provider))),
        };
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", (await factory.LoginAsync(client)).AccessToken);
        var category = await CreateCategoryAsync(client, "SERVIDORES");

        var response = await client.PostAsJsonAsync("/api/products", Request(category.CategoryId, 1m));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(0, await ScalarAsync("SELECT count(*) FROM \"Products\""));
        var failure = Assert.Single(await AuditAsync(client, "?entityType=Producto"));
        Assert.Equal("Fallo: InvalidOperationException", failure.Result);
    }

    [Fact]
    public async Task A_rejected_operation_is_recorded_as_a_failure()
    {
        using var client = await CreateAdminClientAsync();
        await CreateCategoryAsync(client, "SERVIDORES");

        await client.PostAsJsonAsync("/api/categories", new { categoryName = "SERVIDORES" });
        await client.DeleteAsync("/api/products/999?reason=no-existe");

        var events = await AuditAsync(client, string.Empty);
        Assert.Equal(2, events.Count(e => e.Result.StartsWith("Fallo", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("?action=Borrar")]
    [InlineData("?entityType=Otro")]
    [InlineData("?from=2026-12-02&to=2026-12-01")]
    [InlineData("?pageSize=101")]
    public async Task Invalid_filters_answer_400(string query)
    {
        using var client = await CreateAdminClientAsync();

        AssertProblem(HttpStatusCode.BadRequest, await client.GetAsync($"/api/audit{query}"));
    }

    [Fact]
    public async Task The_audit_requires_a_token()
    {
        using var client = Factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/audit")).StatusCode);
    }

    private static ProductRequest Request(int categoryId, decimal price) =>
        new() { ProductName = "VM", CategoryId = categoryId, UnitPrice = price };

    private static async Task<UpdateProductRequest> UpdateAsync(
        HttpClient client,
        string url,
        int categoryId,
        decimal price) =>
        new()
        {
            ProductName = "VM",
            CategoryId = categoryId,
            UnitPrice = price,
            Version = (await client.GetFromJsonAsync<ProductResponse>(url))!.Version,
        };

    private static async Task<int> CreateProductAsync(HttpClient client, int categoryId, decimal price)
    {
        var response = await client.PostAsJsonAsync("/api/products", Request(categoryId, price));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProductResponse>())!.ProductId;
    }

    private static async Task<List<AuditResponse>> AuditAsync(HttpClient client, string query) =>
        [.. (await client.GetFromJsonAsync<PagedResponse<AuditResponse>>($"/api/audit{query}"))!.Items];

    private async Task<long> ScalarAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    private sealed class FailingAfterAdd(IProductRepository inner) : IProductRepository
    {
        public Task<ProductListResult> ListAsync(ProductListFilter filter, CancellationToken cancellationToken) =>
            inner.ListAsync(filter, cancellationToken);

        public IAsyncEnumerable<Product> StreamAsync(ProductListFilter filter, CancellationToken cancellationToken) =>
            inner.StreamAsync(filter, cancellationToken);

        public Task<Product?> FindWithCategoryAsync(int productId, CancellationToken cancellationToken) =>
            inner.FindWithCategoryAsync(productId, cancellationToken);

        public Task<Product?> FindForUpdateAsync(int productId, CancellationToken cancellationToken) =>
            inner.FindForUpdateAsync(productId, cancellationToken);

        public async Task AddAsync(Product product, CancellationToken cancellationToken)
        {
            await inner.AddAsync(product, cancellationToken);
            throw new InvalidOperationException("Fallo forzado.");
        }

        public Task<SaveStatus> TrySaveAsync(Product product, CancellationToken cancellationToken) =>
            inner.TrySaveAsync(product, cancellationToken);

        public Task<ProductDeleteStatus> DeleteAsync(int productId, CancellationToken cancellationToken) =>
            inner.DeleteAsync(productId, cancellationToken);
    }
}
