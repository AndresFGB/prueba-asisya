using Catalog.Domain.Entities;

namespace Catalog.Application.Suppliers;

public interface ISupplierRepository
{
    /// <summary>Página ordenada por nombre y total con la misma búsqueda.</summary>
    Task<(IReadOnlyList<Supplier> Items, int TotalCount)> ListAsync(
        int offset,
        int pageSize,
        string? search,
        CancellationToken cancellationToken);

    /// <summary>Solo lectura; null si no existe.</summary>
    Task<Supplier?> FindByIdAsync(int supplierId, CancellationToken cancellationToken);

    /// <summary>Para modificar: los cambios se guardan con <see cref="SaveAsync"/>.</summary>
    Task<Supplier?> FindForUpdateAsync(int supplierId, CancellationToken cancellationToken);

    Task AddAsync(Supplier supplier, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}
