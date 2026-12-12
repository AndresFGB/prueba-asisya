using Catalog.Application.Categories;
using Catalog.Domain.Entities;
using Moq;

namespace Catalog.UnitTests.Catalog;

/// <summary>Creación y consulta de categorías, con su mapeo (R02F, R03F, R07NF).</summary>
public class CategoryServiceTests
{
    private readonly Mock<ICategoryRepository> _categories = new(MockBehavior.Strict);

    [Fact]
    public async Task Create_maps_every_field_trims_the_name_and_returns_the_new_id()
    {
        _categories.Setup(repository => repository.TryAddAsync(It.IsAny<Category>(), CancellationToken.None))
            .Callback<Category, CancellationToken>((category, _) => category.CategoryId = 7)
            .ReturnsAsync(true);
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
    }

    [Fact]
    public async Task Create_returns_null_when_the_name_already_exists()
    {
        _categories.Setup(repository => repository.TryAddAsync(It.IsAny<Category>(), CancellationToken.None))
            .ReturnsAsync(false);

        var response = await Service().CreateAsync(
            new CreateCategoryRequest { CategoryName = "CLOUD" },
            CancellationToken.None);

        Assert.Null(response);
    }

    [Fact]
    public async Task List_maps_every_category()
    {
        _categories.Setup(repository => repository.ListAsync(CancellationToken.None))
            .ReturnsAsync(
            [
                new Category { CategoryId = 1, CategoryName = "CLOUD", Description = "d", Picture = "/c.webp" },
                new Category { CategoryId = 2, CategoryName = "SERVIDORES" },
            ]);

        var response = await Service().ListAsync(CancellationToken.None);

        Assert.Equal(["CLOUD", "SERVIDORES"], response.Select(category => category.CategoryName));
        Assert.Equal((1, "d", "/c.webp"), (response[0].CategoryId, response[0].Description, response[0].Picture));
    }

    private CategoryService Service() => new(_categories.Object);
}
