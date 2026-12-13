using Catalog.Domain.Entities;

namespace Catalog.Application.Categories;

public static class CategoryMappings
{
    public static Category ToCategory(this CreateCategoryRequest request) =>
        new()
        {
            CategoryName = request.CategoryName.Trim(),
            Description = request.Description,
            Picture = request.Picture,
        };

    public static void ApplyTo(this UpdateCategoryRequest request, Category category)
    {
        category.CategoryName = request.CategoryName.Trim();
        category.Description = request.Description;
        category.Picture = request.Picture;
    }

    public static CategoryResponse ToResponse(this Category category) =>
        new()
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description,
            Picture = category.Picture,
            Version = category.Version,
        };
}
