using Catalog.Application.Audit;
using Catalog.Application.Caching;
using Catalog.Application.Categories;
using Catalog.Application.Common;
using Catalog.Application.Options;
using Catalog.Application.Products;
using Catalog.Application.Suppliers;
using Catalog.Domain.Entities;
using Catalog.UnitTests.Audit;
using Moq;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace Catalog.UnitTests.Catalog;

/// <summary>Casos de uso de producto, su mapeo y la caché (R04F, R11F–R13F, R36NF).</summary>
public class ProductServiceTests
{
    private static readonly Category Cloud = new() { CategoryId = 2, CategoryName = "CLOUD", Picture = "/c.webp" };

    private readonly Mock<IProductRepository> _products = new(MockBehavior.Strict);
    private readonly Mock<ICategoryRepository> _categories = new(MockBehavior.Strict);
    private readonly Mock<ISupplierRepository> _suppliers = new(MockBehavior.Strict);
    private readonly Mock<ICatalogCache> _cache = new(MockBehavior.Strict);

    public ProductServiceTests()
    {
        _categories.Setup(repository => repository.FindByIdAsync(Cloud.CategoryId, CancellationToken.None))
            .ReturnsAsync(Cloud);
        _categories.Setup(repository => repository.FindByIdAsync(99, CancellationToken.None))
            .ReturnsAsync((Category?)null);
        _suppliers.Setup(repository => repository.FindByIdAsync(3, CancellationToken.None))
            .ReturnsAsync(new Supplier { SupplierId = 3, CompanyName = "Andes Tec" });
        _suppliers.Setup(repository => repository.FindByIdAsync(88, CancellationToken.None))
            .ReturnsAsync((Supplier?)null);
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

        var result = await Service().CreateAsync(
            new ProductRequest { ProductName = " VM ", CategoryId = Cloud.CategoryId },
            CancellationToken.None);

        Assert.Equal(ProductWriteStatus.Saved, result.Status);
        var response = result.Product!;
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
        var result = await Service().CreateAsync(
            new ProductRequest { ProductName = "VM", CategoryId = 99 },
            CancellationToken.None);

        Assert.Equal(ProductWriteStatus.CategoryNotFound, result.Status);
        _products.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Create_keeps_an_existing_supplier()
    {
        _products.Setup(repository => repository.AddAsync(It.IsAny<Product>(), CancellationToken.None))
            .Returns(Task.CompletedTask);

        var result = await Service().CreateAsync(
            new ProductRequest { ProductName = "VM", CategoryId = Cloud.CategoryId, SupplierId = 3 },
            CancellationToken.None);

        Assert.Equal((3, "Andes Tec"), (result.Product!.SupplierId, result.Product.SupplierName));
    }

    [Fact]
    public async Task Create_with_unknown_supplier_saves_nothing()
    {
        var result = await Service().CreateAsync(
            new ProductRequest { ProductName = "VM", CategoryId = Cloud.CategoryId, SupplierId = 88 },
            CancellationToken.None);

        Assert.Equal(ProductWriteStatus.SupplierNotFound, result.Status);
        _products.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Create_does_not_invalidate_any_cached_entry()
    {
        _products.Setup(repository => repository.AddAsync(It.IsAny<Product>(), CancellationToken.None))
            .Returns(Task.CompletedTask);

        await Service().CreateAsync(
            new ProductRequest { ProductName = "VM", CategoryId = Cloud.CategoryId },
            CancellationToken.None);

        _cache.Verify(cache => cache.Remove(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Get_maps_the_product_with_its_category()
    {
        var product = Existing();
        product.Category = Cloud;
        _products.Setup(repository => repository.FindWithCategoryAsync(5, CancellationToken.None))
            .ReturnsAsync(product);
        CacheMissing();
        _cache.Setup(cache => cache.Set("product:5", It.IsAny<ProductResponse>()));

        var response = await Service().GetAsync(5, false, CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal("CLOUD", response.CategoryName);
        Assert.Equal("/c.webp", response.CategoryPicture);
        Assert.Equal(3, response.SupplierId);
        Assert.Equal(9.5m, response.UnitPrice);
        _cache.Verify(cache => cache.Set("product:5", It.Is<ProductResponse>(cached => cached.ProductId == 5)));
    }

    [Fact]
    public async Task Get_returns_null_for_an_unknown_product_and_caches_nothing()
    {
        _products.Setup(repository => repository.FindWithCategoryAsync(5, CancellationToken.None))
            .ReturnsAsync((Product?)null);
        CacheMissing();

        Assert.Null(await Service().GetAsync(5, false, CancellationToken.None));

        _cache.Verify(cache => cache.Set(It.IsAny<string>(), It.IsAny<ProductResponse>()), Times.Never);
    }

    [Fact]
    public async Task Get_serves_a_cached_product_without_querying_the_repository()
    {
        var cached = new ProductResponse { ProductId = 5, ProductName = "De la caché" };
        _cache
            .Setup(cache => cache.TryGet<ProductResponse>("product:5", out It.Ref<ProductResponse?>.IsAny))
            .Returns((CacheLookup<ProductResponse>)((string _, out ProductResponse? found) =>
            {
                found = cached;
                return true;
            }));

        var response = await Service().GetAsync(5, false, CancellationToken.None);

        Assert.Same(cached, response);
        _products.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Update_replaces_the_editable_fields_including_the_supplier()
    {
        var product = Existing();
        _products.Setup(repository => repository.FindForUpdateAsync(5, CancellationToken.None))
            .ReturnsAsync(product);
        _products.Setup(repository => repository.TrySaveAsync(product, CancellationToken.None)).ReturnsAsync(SaveStatus.Saved);
        _cache.Setup(cache => cache.Remove("product:5"));
        var request = new UpdateProductRequest
        {
            Version = 0,
            ProductName = "Nuevo",
            CategoryId = Cloud.CategoryId,
            QuantityPerUnit = "1 mes",
            UnitPrice = 20.25m,
            UnitsInStock = 1,
            UnitsOnOrder = 2,
            ReorderLevel = 3,
            Discontinued = true,
            SupplierId = 3,
        };

        var result = await Service().UpdateAsync(5, request, null,
            CancellationToken.None);

        Assert.Equal(ProductWriteStatus.Saved, result.Status);
        var response = result.Product!;
        Assert.Equal((5, 3), (response.ProductId, response.SupplierId));
        Assert.Equal(("Nuevo", "1 mes"), (response.ProductName, response.QuantityPerUnit));
        Assert.Equal(20.25m, response.UnitPrice);
        Assert.Equal((short)1, response.UnitsInStock);
        Assert.Equal((short)2, response.UnitsOnOrder);
        Assert.Equal((short)3, response.ReorderLevel);
        Assert.True(response.Discontinued);
        _cache.Verify(cache => cache.Remove("product:5"), Times.Once);
    }

    [Theory]
    [InlineData(false, 2, ProductWriteStatus.ProductNotFound)]
    [InlineData(true, 99, ProductWriteStatus.CategoryNotFound)]
    public async Task Update_saves_nothing_when_product_or_category_is_missing(
        bool productExists,
        int categoryId,
        ProductWriteStatus expected)
    {
        var product = Existing();
        _products.Setup(repository => repository.FindForUpdateAsync(5, CancellationToken.None))
            .ReturnsAsync(productExists ? product : null);

        var result = await Service().UpdateAsync(
            5,
            new UpdateProductRequest { ProductName = "Nuevo", CategoryId = categoryId, Version = 0 },
            null,
            CancellationToken.None);

        Assert.Equal(expected, result.Status);
        Assert.Equal("VM", product.ProductName);
        _products.Verify(
            repository => repository.TrySaveAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _cache.Verify(cache => cache.Remove(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Update_without_supplier_clears_it()
    {
        var product = Existing();
        _products.Setup(repository => repository.FindForUpdateAsync(5, CancellationToken.None))
            .ReturnsAsync(product);
        _products.Setup(repository => repository.TrySaveAsync(product, CancellationToken.None)).ReturnsAsync(SaveStatus.Saved);
        _cache.Setup(cache => cache.Remove("product:5"));

        await Service().UpdateAsync(
            5,
            new UpdateProductRequest { ProductName = "Nuevo", CategoryId = Cloud.CategoryId, Version = 0 },
            null,
            CancellationToken.None);

        Assert.Null(product.SupplierId);
    }

    [Fact]
    public async Task Update_with_unknown_supplier_saves_nothing()
    {
        var product = Existing();
        _products.Setup(repository => repository.FindForUpdateAsync(5, CancellationToken.None))
            .ReturnsAsync(product);

        var result = await Service().UpdateAsync(
            5,
            new UpdateProductRequest { ProductName = "Nuevo", CategoryId = Cloud.CategoryId, Version = 0, SupplierId = 88 },
            null,
            CancellationToken.None);

        Assert.Equal(ProductWriteStatus.SupplierNotFound, result.Status);
        Assert.Equal(("VM", (int?)3), (product.ProductName, product.SupplierId));
    }

    [Theory]
    [InlineData(SaveStatus.NotFound, ProductWriteStatus.ProductNotFound)]
    [InlineData(SaveStatus.Stale, ProductWriteStatus.StaleVersion)]
    public async Task Update_reports_what_happened_between_reading_and_saving(
        SaveStatus saved,
        ProductWriteStatus expected)
    {
        var product = Existing();
        _products.Setup(repository => repository.FindForUpdateAsync(5, CancellationToken.None))
            .ReturnsAsync(product);
        _products.Setup(repository => repository.TrySaveAsync(product, CancellationToken.None)).ReturnsAsync(saved);

        var result = await Service().UpdateAsync(
            5,
            new UpdateProductRequest { ProductName = "Nuevo", CategoryId = Cloud.CategoryId, Version = 0 },
            null,
            CancellationToken.None);

        Assert.Equal(expected, result.Status);
        _cache.Verify(cache => cache.Remove(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Update_with_an_old_version_changes_nothing()
    {
        var product = Existing();
        product.Version = 8;
        _products.Setup(repository => repository.FindForUpdateAsync(5, CancellationToken.None))
            .ReturnsAsync(product);

        var result = await Service().UpdateAsync(
            5,
            new UpdateProductRequest { ProductName = "Nuevo", CategoryId = Cloud.CategoryId, Version = 7 },
            null,
            CancellationToken.None);

        Assert.Equal(ProductWriteStatus.StaleVersion, result.Status);
        Assert.Equal("VM", product.ProductName);
        _products.Verify(
            repository => repository.TrySaveAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(ProductDeleteStatus.Deleted)]
    [InlineData(ProductDeleteStatus.NotFound)]
    [InlineData(ProductDeleteStatus.HasSales)]
    public async Task Delete_reports_the_outcome_and_forgets_only_a_deleted_product(ProductDeleteStatus outcome)
    {
        _products.Setup(repository => repository.DeleteAsync(5, CancellationToken.None)).ReturnsAsync(outcome);
        _products.Setup(repository => repository.FindWithCategoryAsync(5, CancellationToken.None))
            .ReturnsAsync(Existing());
        var deleted = outcome == ProductDeleteStatus.Deleted;
        if (deleted)
        {
            _cache.Setup(cache => cache.Remove("product:5"));
        }

        Assert.Equal(outcome, await Service().DeleteAsync(5, "obsoleto", CancellationToken.None));
        _cache.Verify(cache => cache.Remove(It.IsAny<string>()), deleted ? Times.Once : Times.Never);
    }

    private static Product Existing() => new()
    {
        ProductId = 5,
        ProductName = "VM",
        CategoryId = 2,
        SupplierId = 3,
        UnitPrice = 9.5m,
    };

    private void CacheMissing() =>
        _cache
            .Setup(cache => cache.TryGet<ProductResponse>("product:5", out It.Ref<ProductResponse?>.IsAny))
            .Returns(false);

    private ProductService Service() =>
        new(
            _products.Object,
            _categories.Object,
            _suppliers.Object,
            _cache.Object,
            OptionsFactory.Create(new PaginationOptions()),
            new FakeAuditTrail(),
            new Mock<IAuditContext>().Object,
            TimeProvider.System);

    private delegate bool CacheLookup<T>(string key, out T? value)
        where T : class;
}
