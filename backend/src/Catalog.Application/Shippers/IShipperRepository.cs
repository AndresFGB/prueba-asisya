using Catalog.Domain.Entities;

namespace Catalog.Application.Shippers;

public interface IShipperRepository
{
    /// <summary>Todos, por identificador: son datos sembrados y pocos (S-20).</summary>
    Task<IReadOnlyList<Shipper>> ListAsync(CancellationToken cancellationToken);
}
