using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>Persistencia de las cargas masivas (R05F, R28F).</summary>
public interface IBulkLoadRepository
{
    Task AddAsync(BulkLoad load, CancellationToken ct);

    Task<BulkLoad?> FindAsync(int bulkLoadId, CancellationToken ct);
}
