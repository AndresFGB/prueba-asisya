using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>Inserta un lote y actualiza el avance de la carga en la misma transacción (R23NF, R01NF).</summary>
public interface IBulkLoadWriter
{
    Task WriteBatchAsync(int bulkLoadId, IReadOnlyList<Product> products, CancellationToken ct);

    Task CompleteAsync(int bulkLoadId, DateTime nowUtc, CancellationToken ct);

    Task FailAsync(int bulkLoadId, DateTime nowUtc, CancellationToken ct);
}
