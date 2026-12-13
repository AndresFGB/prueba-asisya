using Catalog.Domain.Entities;

namespace Catalog.Application.Categories;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken);

    Task<Category?> FindByIdAsync(int categoryId, CancellationToken cancellationToken);

    /// <summary>Busca por nombre exacto; distingue mayúsculas como la unicidad U1.</summary>
    Task<Category?> FindByNameAsync(string categoryName, CancellationToken cancellationToken);

    /// <summary>Guarda la categoría; devuelve false si el nombre ya existe (U1).</summary>
    Task<bool> TryAddAsync(Category category, CancellationToken cancellationToken);
}
