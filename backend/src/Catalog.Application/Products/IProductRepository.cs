using Catalog.Domain.Entities;

namespace Catalog.Application.Products;

public interface IProductRepository
{
    /// <summary>Página del listado y total con los mismos filtros (R07F).</summary>
    Task<ProductListResult> ListAsync(ProductListFilter filter, CancellationToken cancellationToken);

    /// <summary>Solo lectura, con la categoría cargada.</summary>
    Task<Product?> FindWithCategoryAsync(int productId, CancellationToken cancellationToken);

    /// <summary>Para modificar: los cambios se guardan con <see cref="TrySaveAsync"/>.</summary>
    Task<Product?> FindForUpdateAsync(int productId, CancellationToken cancellationToken);

    Task AddAsync(Product product, CancellationToken cancellationToken);

    /// <summary>Guarda los cambios; devuelve false si el producto ya no existe.</summary>
    Task<bool> TrySaveAsync(Product product, CancellationToken cancellationToken);

    /// <summary>No borra un producto que aparece en alguna orden (R72F).</summary>
    Task<ProductDeleteStatus> DeleteAsync(int productId, CancellationToken cancellationToken);
}
