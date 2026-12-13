using Catalog.Application.Caching;
using Catalog.Application.Categories;
using Catalog.Application.Common;
using Catalog.Domain.Entities;
using Catalog.UnitTests.Audit;
using Moq;

namespace Catalog.UnitTests.Catalog;

/// <summary>Creación y consulta de categorías, con su mapeo y la caché (R02F, R03F, R36NF).</summary>
public class CategoryServiceTests
{
    private readonly Mock<ICategoryRepository> _categories = new(MockBehavior.Strict);
    private readonly Mock<ICatalogCache> _cache = new(MockBehavior.Strict);

    [Fact]
    public async Task Create_maps_every_field_trims_the_name_and_returns_the_new_id()
    {
        _categories.Setup(repository => repository.TryAddAsync(It.IsAny<Category>(), CancellationToken.None))
            .Callback<Category, CancellationToken>((category, _) => category.CategoryId = 7)
            .ReturnsAsync(true);
        _cache.Setup(cache => cache.Remove("categories"));
        var request = new CreateCategoryRequest
        {
            CategoryName = "  CLOUD ",
            Description = "Servicios en la nube",
            Picture = "/img/cloud.webp",
        };

        var response = await Service().CreateAsync(request, CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(7, response.CategoryId);
        Assert.Equal("CLOUD", response.CategoryName);
        Assert.Equal("Servicios en la nube", response.Description);
        Assert.Equal("/img/cloud.webp", response.Picture);
        _cache.Verify(cache => cache.Remove("categories"), Times.Once);
    }

    [Fact]
    public async Task Create_returns_null_when_the_name_already_exists_and_keeps_the_cache()
    {
        _categories.Setup(repository => repository.TryAddAsync(It.IsAny<Category>(), CancellationToken.None))
            .ReturnsAsync(false);

        var response = await Service().CreateAsync(
            new CreateCategoryRequest { CategoryName = "CLOUD" },
            CancellationToken.None);

        Assert.Null(response);
        _cache.Verify(cache => cache.Remove(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task List_maps_every_category_and_caches_the_list()
    {
        _categories.Setup(repository => repository.ListAsync(CancellationToken.None))
            .ReturnsAsync(
            [
                new Category { CategoryId = 1, CategoryName = "CLOUD", Description = "d", Picture = "/c.webp" },
                new Category { CategoryId = 2, CategoryName = "SERVIDORES" },
            ]);
        CacheMissing();
        _cache.Setup(cache => cache.Set("categories", It.IsAny<IReadOnlyList<CategoryResponse>>()));

        var response = await Service().ListAsync(false, CancellationToken.None);

        Assert.Equal(["CLOUD", "SERVIDORES"], response.Select(category => category.CategoryName));
        Assert.Equal((1, "d", "/c.webp"), (response[0].CategoryId, response[0].Description, response[0].Picture));
        _cache.Verify(cache => cache.Set("categories", It.IsAny<IReadOnlyList<CategoryResponse>>()));
    }

    [Fact]
    public async Task List_serves_the_cached_categories_without_querying_the_repository()
    {
        IReadOnlyList<CategoryResponse> cached = [new CategoryResponse { CategoryId = 1, CategoryName = "CLOUD" }];
        _cache
            .Setup(cache => cache.TryGet<IReadOnlyList<CategoryResponse>>(
                "categories",
                out It.Ref<IReadOnlyList<CategoryResponse>?>.IsAny))
            .Returns((CacheLookup<IReadOnlyList<CategoryResponse>>)(
                (string _, out IReadOnlyList<CategoryResponse>? found) =>
                {
                    found = cached;
                    return true;
                }));

        var response = await Service().ListAsync(false, CancellationToken.None);

        Assert.Same(cached, response);
        _categories.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task List_with_fresh_data_skips_the_cached_categories()
    {
        _categories.Setup(repository => repository.ListAsync(CancellationToken.None)).ReturnsAsync([]);
        _cache.Setup(cache => cache.Set("categories", It.IsAny<IReadOnlyList<CategoryResponse>>()));

        Assert.Empty(await Service().ListAsync(true, CancellationToken.None));

        _categories.Verify(repository => repository.ListAsync(CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData(SaveStatus.Saved, CategoryWriteStatus.Saved)]
    [InlineData(SaveStatus.NotFound, CategoryWriteStatus.NotFound)]
    [InlineData(SaveStatus.Stale, CategoryWriteStatus.StaleVersion)]
    [InlineData(SaveStatus.DuplicateName, CategoryWriteStatus.DuplicateName)]
    public async Task Update_reports_the_outcome_and_forgets_the_list_only_when_saved(
        SaveStatus saved,
        CategoryWriteStatus expected)
    {
        var category = new Category { CategoryId = 4, CategoryName = "REDES", Version = 3 };
        _categories.Setup(repository => repository.FindForUpdateAsync(4, CancellationToken.None))
            .ReturnsAsync(category);
        _categories.Setup(repository => repository.TrySaveAsync(category, CancellationToken.None))
            .ReturnsAsync(saved);
        var stored = saved == SaveStatus.Saved;
        if (stored)
        {
            _cache.Setup(cache => cache.Remove("categories"));
        }

        var result = await Service().UpdateAsync(
            4,
            new UpdateCategoryRequest { CategoryName = " RED ", Version = 3 },
            null,
            CancellationToken.None);

        Assert.Equal(expected, result.Status);
        Assert.Equal(stored ? "RED" : null, result.Category?.CategoryName);
        _cache.Verify(cache => cache.Remove(It.IsAny<string>()), stored ? Times.Once : Times.Never);
    }

    [Theory]
    [InlineData(false, CategoryWriteStatus.NotFound)]
    [InlineData(true, CategoryWriteStatus.StaleVersion)]
    public async Task Update_saves_nothing_when_missing_or_outdated(bool exists, CategoryWriteStatus expected)
    {
        var category = new Category { CategoryId = 4, CategoryName = "REDES", Version = 3 };
        _categories.Setup(repository => repository.FindForUpdateAsync(4, CancellationToken.None))
            .ReturnsAsync(exists ? category : null);

        var result = await Service().UpdateAsync(
            4,
            new UpdateCategoryRequest { CategoryName = "RED", Version = 2 },
            null,
            CancellationToken.None);

        Assert.Equal(expected, result.Status);
        Assert.Equal("REDES", category.CategoryName);
    }

    [Theory]
    [InlineData(CategoryDeleteStatus.Deleted)]
    [InlineData(CategoryDeleteStatus.NotFound)]
    [InlineData(CategoryDeleteStatus.HasProducts)]
    public async Task Delete_reports_the_outcome_and_forgets_the_list_only_when_deleted(CategoryDeleteStatus outcome)
    {
        _categories.Setup(repository => repository.FindByIdAsync(4, CancellationToken.None))
            .ReturnsAsync(new Category { CategoryId = 4, CategoryName = "REDES" });
        _categories.Setup(repository => repository.DeleteAsync(4, CancellationToken.None)).ReturnsAsync(outcome);
        var deleted = outcome == CategoryDeleteStatus.Deleted;
        if (deleted)
        {
            _cache.Setup(cache => cache.Remove("categories"));
        }

        Assert.Equal(outcome, await Service().DeleteAsync(4, "sobra", CancellationToken.None));
        _cache.Verify(cache => cache.Remove(It.IsAny<string>()), deleted ? Times.Once : Times.Never);
    }

    private void CacheMissing() =>
        _cache
            .Setup(cache => cache.TryGet<IReadOnlyList<CategoryResponse>>(
                "categories",
                out It.Ref<IReadOnlyList<CategoryResponse>?>.IsAny))
            .Returns(false);

    private CategoryService Service() => new(_categories.Object, _cache.Object, new FakeAuditTrail());

    private delegate bool CacheLookup<T>(string key, out T? value)
        where T : class;
}
