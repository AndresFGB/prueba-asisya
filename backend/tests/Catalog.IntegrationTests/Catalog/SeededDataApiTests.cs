using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Employees;
using Catalog.Application.Shippers;
using Catalog.IntegrationTests.Infrastructure;

namespace Catalog.IntegrationTests.Catalog;

/// <summary>Empleados y transportadoras sembrados (R62F, R63F).</summary>
[Collection(PostgresCollection.Name)]
public class SeededDataApiTests(PostgresFixture fixture) : CatalogApiTest(fixture)
{
    [Fact]
    public async Task Employees_show_the_manager_and_who_each_seller_reports_to()
    {
        using var client = await CreateAdminClientAsync();

        var employees = (await client.GetFromJsonAsync<List<EmployeeResponse>>("/api/employees"))!;

        var manager = Assert.Single(employees, employee => employee.ReportsTo is null);
        Assert.Equal("Jefe de ventas", manager.Title);
        var sellers = employees.Where(employee => employee.Title == "Vendedor").ToList();
        Assert.True(sellers.Count >= 3);
        Assert.All(sellers, seller =>
        {
            Assert.Equal(manager.EmployeeId, seller.ReportsTo);
            Assert.Equal($"{manager.FirstName} {manager.LastName}", seller.ReportsToName);
        });
    }

    [Fact]
    public async Task Shippers_are_listed_with_name_and_phone()
    {
        using var client = await CreateAdminClientAsync();

        var shippers = (await client.GetFromJsonAsync<List<ShipperResponse>>("/api/shippers"))!;

        Assert.True(shippers.Count >= 3);
        Assert.All(shippers, shipper =>
        {
            Assert.False(string.IsNullOrWhiteSpace(shipper.CompanyName));
            Assert.False(string.IsNullOrWhiteSpace(shipper.Phone));
        });
    }

    [Theory]
    [InlineData("/api/employees")]
    [InlineData("/api/shippers")]
    public async Task Without_token_answers_401(string path)
    {
        using var client = Factory.CreateClient();

        AssertProblem(HttpStatusCode.Unauthorized, await client.GetAsync(path));
    }
}
