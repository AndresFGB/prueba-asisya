using Catalog.Application.Categories;
using Catalog.Application.Products;
using Catalog.Domain.Entities;
using Moq;

namespace Catalog.UnitTests.Catalog;

/// <summary>Casos de uso de producto y su mapeo (R04F, R11F–R13F, R07NF).</summary>
public class ProductServiceTests
{
    private static readonly Category Cloud = new() { CategoryId = 2, CategoryName = "CLOUD", Picture = "/c.webp" };

    private readonly Mock<IProductRepository> _products = new(MockBehavior.Strict);
    private readonly Mock<ICategoryRepository> _categories = new(MockBehavior.Strict);

    public ProductServiceTests()
    {
        _categories.Setup(repository => repository.FindByIdAsync(Cloud.CategoryId, CancellationToken.None))
            .ReturnsAsync(Cloud);
        _categories.Setup(repository => repository.FindByIdAsync(99, CancellationToken.None))
            .ReturnsAsync((Category?)null);
    }

    [Fact]
    public async Task Create_defaults_omitted_numbers_to_zero_and_discontinued_to_false()
    {
        Product? saved = null;
        _products.Setup(repository => repository.AddAsync(It.IsAny<Product>(), CancellationToken.None))
            .Callback<Product, CancellationToken>((product, _) =>
            {
                product.ProductId = 5;
                saved = product;
            })
            .Returns(Task.CompletedTask);

        var response = await Service().CreateAsync(
            new ProductRequest { ProductName = " VM ", CategoryId = Cloud.CategoryId },
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.NotNull(saved);
        Assert.Null(saved.Category);
        Assert.Equal(5, response.ProductId);
        Assert.Equal("VM", response.ProductName);
        Assert.Equal((2, "CLOUD", "/c.webp"), (response.CategoryId, response.CategoryName, response.CategoryPicture));
        Assert.Equal(0m, response.UnitPrice);
        Assert.Equal((short)0, response.UnitsInStock);
        Assert.Equal((short)0, response.UnitsOnOrder);
        Assert.Equal((short)0, response.ReorderLevel);
        Assert.False(response.Discontinued);
        Assert.Null(response.QuantityPerUnit);
        Assert.Null(response.SupplierId);
    }

    [Fact]
    public async Task Create_with_unknown_category_saves_nothing()
    {
        var response = await Service().CreateAsync(
            new ProductRequest { ProductName = "VM", CategoryId = 99 },
            CancellationToken.None);

        Assert.Null(response);
        _products.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Get_maps_the_product_with_its_category()
    {
        var product = Existing();
        product.Category = Cloud;
        _products.Setup(repository => repository.FindWithCategoryAsync(5, CancellationToken.None))
            .ReturnsAsync(product);

        var response = await Service().GetAsync(5, CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal("CLOUD", response.CategoryName);
        Assert.Equal("/c.webp", response.CategoryPicture);
        Assert.Equal(3, response.SupplierId);
        Assert.Equal(9.5m, response.UnitPrice);
    }

    [Fact]
    public async Task Get_returns_null_for_an_unknown_product()
    {
        _products.Setup(repository => repository.FindWithCategoryAsync(5, CancellationToken.None))
            .ReturnsAsync((Product?)null);

        Assert.Null(await Service().GetAsync(5, CancellationToken.None));
    }

    [Fact]
    public async Task Update_replaces_the_editable_fields_and_keeps_the_supplier()
    {
        var product = Existing();
        _products.Setup(repository => repository.FindForUpdateAsync(5, CancellationToken.None))
            .ReturnsAsync(product);
        _products.Setup(repository => repository.TrySaveAsync(product, CancellationToken.None)).ReturnsAsync(true);
        var request = new ProductRequest
        {
            ProductName = "Nuevo",
            CategoryId = Cloud.CategoryId,
            QuantityPerUnit = "1 mes",
            UnitPrice = 20.25m,
            UnitsInStock = 1,
            UnitsOnOrder = 2,
            ReorderLevel = 3,
            Discontinued = true,
        };

        var result = await Service().UpdateAsync(5, request, CancellationToken.None);

        Assert.Equal(ProductUpdateStatus.Updated, result.Status);
        var response = result.Product!;
        Assert.Equal((5, 3), (response.ProductId, response.SupplierId));
        Assert.Equal(("Nuevo", "1 mes"), (response.ProductName, response.QuantityPerUnit));
        Assert.Equal(20.25m, response.UnitPrice);
        Assert.Equal((short)1, response.UnitsInStock);
        Assert.Equal((short)2, response.UnitsOnOrder);
        Assert.Equal((short)3, response.ReorderLevel);
        Assert.True(response.Discontinued);
    }

    [Theory]
    [InlineData(false, 2, ProductUpdateStatus.ProductNotFound)]
    [InlineData(true, 99, ProductUpdateStatus.CategoryNotFound)]
    public async Task Update_saves_nothing_when_product_or_category_is_missing(
        bool productExists,
        int categoryId,
        ProductUpdateStatus expected)
    {
        var product = Existing();
        _products.Setup(repository => repository.FindForUpdateAsync(5, CancellationToken.None))
            .ReturnsAsync(productExists ? product : null);

        var result = await Service().UpdateAsync(
            5,
            new ProductRequest { ProductName = "Nuevo", CategoryId = categoryId },
            CancellationToken.None);

        Assert.Equal(expected, result.Status);
        Assert.Equal("VM", product.ProductName);
        _products.Verify(
            repository => repository.TrySaveAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Update_answers_not_found_when_the_product_is_deleted_meanwhile()
    {
        var product = Existing();
        _products.Setup(repository => repository.FindForUpdateAsync(5, CancellationToken.None))
            .ReturnsAsync(product);
        _products.Setup(repository => repository.TrySaveAsync(product, CancellationToken.None)).ReturnsAsync(false);

        var result = await Service().UpdateAsync(
            5,
            new ProductRequest { ProductName = "Nuevo", CategoryId = Cloud.CategoryId },
            CancellationToken.None);

        Assert.Equal(ProductUpdateStatus.ProductNotFound, result.Status);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delete_reports_whether_the_product_existed(bool existed)
    {
        _products.Setup(repository => repository.DeleteAsync(5, CancellationToken.None)).ReturnsAsync(existed);

        Assert.Equal(existed, await Service().DeleteAsync(5, CancellationToken.None));
    }

    private static Product Existing() => new()
    {
        ProductId = 5,
        ProductName = "VM",
        CategoryId = 2,
        SupplierId = 3,
        UnitPrice = 9.5m,
    };

    private ProductService Service() => new(_products.Object, _categories.Object);
}
