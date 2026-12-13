using Catalog.Application.Common;
using Catalog.Domain.Entities;

namespace Catalog.Application.Products;

public interface IProductRepository
{
    /// <summary>Página del listado y total con los mismos filtros (R07F).</summary>
    Task<ProductListResult> ListAsync(ProductListFilter filter, CancellationToken cancellationToken);

    /// <summary>Todos los productos del filtro, en su orden y de uno en uno; ignora la página (R35F).</summary>
    IAsyncEnumerable<Product> StreamAsync(ProductListFilter filter, CancellationToken cancellationToken);

    /// <summary>Solo lectura, con la categoría cargada.</summary>
    Task<Product?> FindWithCategoryAsync(int productId, CancellationToken cancellationToken);

    /// <summary>Para modificar: los cambios se guardan con <see cref="TrySaveAsync"/>.</summary>
    Task<Product?> FindForUpdateAsync(int productId, CancellationToken cancellationToken);

    Task AddAsync(Product product, CancellationToken cancellationToken);

    /// <summary>Guarda los cambios, salvo que el producto ya no exista o haya cambiado (R39F).</summary>
    Task<SaveStatus> TrySaveAsync(Product product, CancellationToken cancellationToken);

    /// <summary>No borra un producto que aparece en alguna orden (R72F).</summary>
    Task<ProductDeleteStatus> DeleteAsync(int productId, CancellationToken cancellationToken);
}
