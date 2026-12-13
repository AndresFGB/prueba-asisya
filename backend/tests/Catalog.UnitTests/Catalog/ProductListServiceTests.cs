using Catalog.Application.Audit;
using Catalog.Application.Caching;
using Catalog.Application.Categories;
using Catalog.Application.Options;
using Catalog.Application.Products;
using Catalog.Application.Suppliers;
using Catalog.Domain.Entities;
using Catalog.UnitTests.Audit;
using Moq;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace Catalog.UnitTests.Catalog;

/// <summary>Listado paginado en Application (R07F, R08F, R09F, R10F, R36F; diseño D2/D4).</summary>
public class ProductListServiceTests
{
    private static readonly Category Cloud = new() { CategoryId = 2, CategoryName = "CLOUD", Picture = "/c.webp" };

    private readonly Mock<IProductRepository> _products = new(MockBehavior.Strict);
    private readonly Mock<ICategoryRepository> _categories = new(MockBehavior.Strict);
    private readonly Mock<ISupplierRepository> _suppliers = new(MockBehavior.Strict);

    [Fact]
    public async Task Page_size_above_the_configured_maximum_is_a_validation_error()
    {
        var result = await Service(maxPageSize: 50)
            .ListAsync(new ProductListQuery { PageSize = 51 }, CancellationToken.None);

        Assert.Null(result);
        _products.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Second_page_returns_its_rows_and_the_totals()
    {
        ProductListFilter? received = null;
        _products.Setup(repository => repository.ListAsync(It.IsAny<ProductListFilter>(), CancellationToken.None))
            .Callback<ProductListFilter, CancellationToken>((filter, _) => received = filter)
            .ReturnsAsync(new ProductListResult([Product(21), Product(22)], 45));

        var result = await Service().ListAsync(
            new ProductListQuery { Page = 2, PageSize = 20, Search = " serv " },
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal((2, 20, 45, 3), (result.Page, result.PageSize, result.TotalCount, result.TotalPages));
        Assert.Equal([21, 22], result.Items.Select(item => item.ProductId));
        Assert.Equal(("CLOUD", "/c.webp"), (result.Items[0].CategoryName, result.Items[0].CategoryPicture));
        Assert.NotNull(received);
        Assert.Equal((20, 20, "serv"), (received.Offset, received.PageSize, received.Search));
        Assert.Equal(
            (ProductSortField.ProductId, ProductSortDirection.Ascending),
            (received.SortField, received.SortDirection));
    }

    [Fact]
    public async Task Page_beyond_the_end_is_empty_and_keeps_the_total()
    {
        _products.Setup(repository => repository.ListAsync(It.IsAny<ProductListFilter>(), CancellationToken.None))
            .ReturnsAsync(new ProductListResult([], 45));

        var result = await Service().ListAsync(
            new ProductListQuery { Page = 10, PageSize = 20 },
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal((10, 20, 45, 3), (result.Page, result.PageSize, result.TotalCount, result.TotalPages));
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Offset_overflow_returns_an_empty_page_without_calling_the_repository()
    {
        var result = await Service().ListAsync(
            new ProductListQuery { Page = int.MaxValue, PageSize = 20 },
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal((int.MaxValue, 20, 0, 0), (result.Page, result.PageSize, result.TotalCount, result.TotalPages));
        Assert.Empty(result.Items);
        _products.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Valid_sort_values_are_translated_to_the_criterion()
    {
        ProductListFilter? received = null;
        _products.Setup(repository => repository.ListAsync(It.IsAny<ProductListFilter>(), CancellationToken.None))
            .Callback<ProductListFilter, CancellationToken>((filter, _) => received = filter)
            .ReturnsAsync(new ProductListResult([], 0));

        await Service().ListAsync(
            new ProductListQuery { SortBy = "PRICE", SortDirection = "dEsC" },
            CancellationToken.None);

        Assert.NotNull(received);
        Assert.Equal(
            (ProductSortField.Price, ProductSortDirection.Descending),
            (received.SortField, received.SortDirection));
    }

    private static Product Product(int id) => new()
    {
        ProductId = id,
        ProductName = $"Producto {id}",
        CategoryId = Cloud.CategoryId,
        Category = Cloud,
        UnitPrice = id,
    };

    private ProductService Service(int maxPageSize = 100) =>
        new(
            _products.Object,
            _categories.Object,
            _suppliers.Object,
            new Mock<ICatalogCache>(MockBehavior.Strict).Object,
            OptionsFactory.Create(new PaginationOptions { MaxPageSize = maxPageSize }),
            new FakeAuditTrail(),
            new Mock<IAuditContext>().Object,
            TimeProvider.System);
}
