using Catalog.Application.Common;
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

    /// <summary>Para modificar: los cambios se guardan con <see cref="TrySaveAsync"/>.</summary>
    Task<Category?> FindForUpdateAsync(int categoryId, CancellationToken cancellationToken);

    Task<SaveStatus> TrySaveAsync(Category category, CancellationToken cancellationToken);

    /// <summary>No borra una categoría con productos (R38F).</summary>
    Task<CategoryDeleteStatus> DeleteAsync(int categoryId, CancellationToken cancellationToken);
}
