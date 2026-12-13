using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Products;
using Catalog.Application.Suppliers;
using Catalog.IntegrationTests.Infrastructure;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Criterios de aceptación de R54F–R56F.</summary>
[Collection(PostgresCollection.Name)]
public class SupplierApiTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    [Fact]
    public async Task Valid_data_creates_the_proveedor()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/suppliers",
            new SupplierRequest { CompanyName = "Andes Tec", City = "Bogotá", Phone = "601" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<SupplierResponse>())!;
        Assert.True(created.SupplierId > 0);
        Assert.Equal(("Andes Tec", "Bogotá", "601"), (created.CompanyName, created.City, created.Phone));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"companyName":"   "}""")]
    [InlineData("""{"companyName":"12345678901234567890123456789012345678901"}""")]
    [InlineData("""{"companyName":"Andes","city":"1234567890123456"}""")]
    public async Task Invalid_data_answers_400_and_creates_nothing(string body)
    {
        using var client = await CreateAdminClientAsync();
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/suppliers", content);

        AssertProblem(HttpStatusCode.BadRequest, response);
        Assert.Equal(0, (await ListAsync(client, string.Empty)).TotalCount);
    }

    [Fact]
    public async Task Search_returns_only_names_that_contain_the_text_ignoring_case()
    {
        using var client = await CreateAdminClientAsync();
        foreach (var name in new[] { "Tecnored", "Andes TEC", "Distribuciones Sur", "100% Cloud" })
        {
            await CreateAsync(client, name);
        }

        var page = await ListAsync(client, "?search=tec");

        Assert.Equal(["Andes TEC", "Tecnored"], page.Items.Select(item => item.CompanyName));
        Assert.Equal(2, page.TotalCount);
        // El comodín es literal (R06NF).
        Assert.Equal("100% Cloud", Assert.Single((await ListAsync(client, "?search=%25")).Items).CompanyName);
    }

    [Fact]
    public async Task List_is_paginated_and_rejects_a_page_above_the_maximum()
    {
        using var client = await CreateAdminClientAsync();
        foreach (var name in new[] { "A", "B", "C" })
        {
            await CreateAsync(client, name);
        }

        var page = await ListAsync(client, "?page=2&pageSize=2");

        Assert.Equal("C", Assert.Single(page.Items).CompanyName);
        Assert.Equal((2, 3, 2), (page.Page, page.TotalCount, page.TotalPages));
        AssertProblem(HttpStatusCode.BadRequest, await client.GetAsync("/api/suppliers?pageSize=101"));
    }

    [Fact]
    public async Task Update_is_reflected_in_the_list()
    {
        using var client = await CreateAdminClientAsync();
        var created = await CreateAsync(client, "Antes");

        var response = await client.PutAsJsonAsync(
            $"/api/suppliers/{created.SupplierId}",
            new SupplierRequest { CompanyName = "Después", Country = "Colombia" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var listed = Assert.Single((await ListAsync(client, string.Empty)).Items);
        Assert.Equal(("Después", "Colombia"), (listed.CompanyName, listed.Country));
    }

    [Fact]
    public async Task Update_of_an_unknown_identifier_answers_404()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PutAsJsonAsync("/api/suppliers/999", new SupplierRequest { CompanyName = "X" });

        AssertProblem(HttpStatusCode.NotFound, response);
    }

    [Fact]
    public async Task Without_token_answers_401()
    {
        using var client = Factory.CreateClient();

        AssertProblem(HttpStatusCode.Unauthorized, await client.GetAsync("/api/suppliers"));
        AssertProblem(
            HttpStatusCode.Unauthorized,
            await client.PostAsJsonAsync("/api/suppliers", new SupplierRequest { CompanyName = "X" }));
        AssertProblem(
            HttpStatusCode.Unauthorized,
            await client.PutAsJsonAsync("/api/suppliers/1", new SupplierRequest { CompanyName = "X" }));
    }

    private static async Task<SupplierResponse> CreateAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/suppliers", new SupplierRequest { CompanyName = name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SupplierResponse>())!;
    }

    private static async Task<PagedResponse<SupplierResponse>> ListAsync(HttpClient client, string query) =>
        (await client.GetFromJsonAsync<PagedResponse<SupplierResponse>>($"/api/suppliers{query}"))!;
}
