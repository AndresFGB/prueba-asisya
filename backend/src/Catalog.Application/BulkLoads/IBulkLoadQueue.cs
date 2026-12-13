using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>Toma una carga Pendiente y la marca EnProceso sin ventana de carrera (R26NF).</summary>
public interface IBulkLoadQueue
{
    Task<BulkLoad?> TryClaimNextAsync(string replicaName, DateTime nowUtc, CancellationToken ct);
}
