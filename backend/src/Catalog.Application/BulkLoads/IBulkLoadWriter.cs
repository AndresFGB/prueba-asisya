using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>Un lote de una carga y la réplica que lo procesa.</summary>
public sealed record BulkBatch(int BulkLoadId, string Owner, int Number, int FirstRow, int Size, int MaxErrors);

/// <summary>Escrituras del proceso de fondo. Todas exigen que la réplica siga siendo la dueña.</summary>
public interface IBulkLoadWriter
{
    /// <summary>
    /// Renueva el arrendamiento (R24NF). Devuelve si se pidió cancelar, o null si la carga ya no es
    /// de esta réplica.
    /// </summary>
    Task<bool?> RenewLeaseAsync(int bulkLoadId, string owner, DateTime leaseUntil, CancellationToken ct);

    /// <summary>
    /// Inserta el lote y avanza la carga en una transacción (R23NF). Las filas que la base rechaza
    /// se aíslan y registran (R45NF), junto con las que ya rechazó la fuente (R30F). Un lote ya
    /// confirmado no se repite (R25NF).
    /// </summary>
    Task WriteBatchAsync(
        BulkBatch batch,
        IReadOnlyList<Product> products,
        IReadOnlyList<BulkLoadError> rejected,
        CancellationToken ct);

    /// <summary>El lote completo falló: queda pendiente y se cuentan sus registros (R30F).</summary>
    Task FailBatchAsync(BulkBatch batch, string code, string message, CancellationToken ct);

    /// <summary>Deja el estado final según los lotes confirmados y la cancelación.</summary>
    Task FinishAsync(int bulkLoadId, string owner, DateTime nowUtc, CancellationToken ct);
}
