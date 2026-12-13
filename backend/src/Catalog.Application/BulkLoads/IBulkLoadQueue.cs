using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>Toma una carga sin ventana de carrera (R26NF).</summary>
public interface IBulkLoadQueue
{
    /// <summary>
    /// Una Pendiente, o una En proceso cuyo arrendamiento venció (R24NF). Si tenía dueño es una
    /// reanudación: se cuenta y se audita en la misma transacción (R46NF).
    /// </summary>
    Task<BulkLoad?> TryClaimNextAsync(string replicaName, DateTime nowUtc, TimeSpan lease, CancellationToken ct);
}
