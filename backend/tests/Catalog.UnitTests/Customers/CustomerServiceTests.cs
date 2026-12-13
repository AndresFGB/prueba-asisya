using Catalog.Application.Common;
using Catalog.Application.Customers;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Moq;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace Catalog.UnitTests.Customers;

/// <summary>Casos de uso de cliente (R59F–R61F).</summary>
public class CustomerServiceTests
{
    private readonly Mock<ICustomerRepository> _customers = new(MockBehavior.Strict);

    [Fact]
    public async Task Create_trims_the_name_and_returns_the_generated_identifier()
    {
        _customers.Setup(repository => repository.AddAsync(It.IsAny<Customer>(), CancellationToken.None))
            .Callback<Customer, CancellationToken>((customer, _) => customer.CustomerId = 4)
            .Returns(Task.CompletedTask);

        var response = await Service().CreateAsync(
            new CustomerRequest { CompanyName = " Andes Tec ", City = "Bogotá" },
            CancellationToken.None);

        Assert.Equal((4, "Andes Tec", "Bogotá"), (response.CustomerId, response.CompanyName, response.City));
    }

    [Fact]
    public async Task List_computes_the_offset_and_trims_the_search()
    {
        IReadOnlyList<Customer> found = [new Customer { CustomerId = 1, CompanyName = "Andes Tec" }];
        _customers.Setup(repository => repository.ListAsync(10, 10, "tec", CancellationToken.None))
            .ReturnsAsync((found, 11));

        var page = await Service().ListAsync(
            new NamedPageQuery { Page = 2, PageSize = 10, Search = " tec " },
            CancellationToken.None);

        Assert.NotNull(page);
        Assert.Equal((11, 2), (page.TotalCount, page.TotalPages));
        Assert.Equal("Andes Tec", Assert.Single(page.Items).CompanyName);
    }

    [Fact]
    public async Task List_rejects_a_page_larger_than_the_maximum()
    {
        Assert.Null(await Service().ListAsync(new NamedPageQuery { PageSize = 101 }, CancellationToken.None));
    }

    [Fact]
    public async Task List_beyond_the_offset_range_is_empty_without_querying()
    {
        var page = await Service().ListAsync(
            new NamedPageQuery { Page = int.MaxValue, PageSize = 100 },
            CancellationToken.None);

        Assert.Empty(page!.Items);
    }

    [Fact]
    public async Task Update_applies_the_changes_and_saves()
    {
        var existing = new Customer { CustomerId = 3, CompanyName = "Antes", Phone = "1" };
        _customers.Setup(repository => repository.FindForUpdateAsync(3, CancellationToken.None))
            .ReturnsAsync(existing);
        _customers.Setup(repository => repository.SaveAsync(CancellationToken.None))
            .Returns(Task.CompletedTask);

        var response = await Service().UpdateAsync(
            3,
            new CustomerRequest { CompanyName = "Después" },
            CancellationToken.None);

        Assert.Equal("Después", response!.CompanyName);
        Assert.Null(existing.Phone);
        _customers.Verify(repository => repository.SaveAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task Update_of_a_missing_customer_returns_null_without_saving()
    {
        _customers.Setup(repository => repository.FindForUpdateAsync(9, CancellationToken.None))
            .ReturnsAsync((Customer?)null);

        Assert.Null(await Service().UpdateAsync(9, new CustomerRequest { CompanyName = "X" }, CancellationToken.None));
    }

    private CustomerService Service() => new(_customers.Object, OptionsFactory.Create(new PaginationOptions()));
}
