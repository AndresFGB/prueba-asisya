using Catalog.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Catalog.IntegrationTests.Schema;

/// <summary>Datos sembrados por las migraciones en una base vacía (R13I, R14I).</summary>
[Collection(PostgresCollection.Name)]
public class SalesSeedTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Migrations_seed_a_manager_and_sellers_who_report_to_the_manager()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());

        var employees = await context.Employees.AsNoTracking().ToListAsync();

        var manager = Assert.Single(employees, employee => employee.ReportsTo is null);
        var sellers = employees.Where(employee => employee.ReportsTo is not null).ToList();
        Assert.True(sellers.Count >= 3);
        Assert.All(sellers, seller => Assert.Equal(manager.EmployeeId, seller.ReportsTo));
    }

    [Fact]
    public async Task Migrations_seed_at_least_three_shippers()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());

        var shippers = await context.Shippers.AsNoTracking().ToListAsync();

        Assert.True(shippers.Count >= 3);
        Assert.All(shippers, shipper => Assert.False(string.IsNullOrWhiteSpace(shipper.Phone)));
    }
}
