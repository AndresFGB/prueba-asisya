using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>Persistencia de las cargas masivas (R05F, R28F).</summary>
public interface IBulkLoadRepository
{
    Task AddAsync(BulkLoad load, CancellationToken ct);

    Task<BulkLoad?> FindAsync(int bulkLoadId, CancellationToken ct);

    /// <summary>Errores de la carga por posición (R71F).</summary>
    Task<IReadOnlyList<BulkLoadError>> ListErrorsAsync(int bulkLoadId, CancellationToken ct);

    /// <summary>De la más reciente a la más antigua (R29F).</summary>
    Task<(IReadOnlyList<BulkLoad> Items, int TotalCount)> ListAsync(int offset, int pageSize, CancellationToken ct);

    /// <summary>Pendiente queda Cancelada; En proceso queda marcada (R31F). False si ya terminó o no existe.</summary>
    Task<bool> TryCancelAsync(int bulkLoadId, DateTime nowUtc, CancellationToken ct);

    /// <summary>
    /// Una Parcial o Fallida vuelve a En proceso sin dueño, sin los errores de sus lotes pendientes (R32F).
    /// </summary>
    Task<bool> TryRetryAsync(int bulkLoadId, CancellationToken ct);

    /// <summary>
    /// Elimina los productos de una carga terminada y descontinúa los vendidos (R33F, R73F). Null si
    /// no se puede deshacer. Se llama dentro de la transacción de la auditoría.
    /// </summary>
    Task<BulkLoadUndo?> TryUndoAsync(int bulkLoadId, int? userId, DateTime nowUtc, CancellationToken ct);
}
