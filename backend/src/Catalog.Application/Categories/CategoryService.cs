namespace Catalog.Application.Categories;

/// <summary>Creación y consulta de categorías (R02F, R03F).</summary>
public sealed class CategoryService(ICategoryRepository categories)
{
    /// <summary>Devuelve la categoría creada, o null si el nombre ya existe.</summary>
    public async Task<CategoryResponse?> CreateAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var category = request.ToCategory();

        return await categories.TryAddAsync(category, cancellationToken) ? category.ToResponse() : null;
    }

    public async Task<IReadOnlyList<CategoryResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var found = await categories.ListAsync(cancellationToken);

        return [.. found.Select(category => category.ToResponse())];
    }
}
