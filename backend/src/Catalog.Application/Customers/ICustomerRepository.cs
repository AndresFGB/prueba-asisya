using Catalog.Domain.Entities;

namespace Catalog.Application.Customers;

public interface ICustomerRepository
{
    /// <summary>Solo lectura; null si no existe.</summary>
    Task<Customer?> FindByIdAsync(int customerId, CancellationToken cancellationToken);

    /// <summary>Página ordenada por nombre y total con la misma búsqueda.</summary>
    Task<(IReadOnlyList<Customer> Items, int TotalCount)> ListAsync(
        int offset,
        int pageSize,
        string? search,
        CancellationToken cancellationToken);

    /// <summary>Para modificar: los cambios se guardan con <see cref="SaveAsync"/>.</summary>
    Task<Customer?> FindForUpdateAsync(int customerId, CancellationToken cancellationToken);

    Task AddAsync(Customer customer, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}
