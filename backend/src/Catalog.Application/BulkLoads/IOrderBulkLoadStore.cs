namespace Catalog.Application.BulkLoads;

/// <summary>Persistencia de la generación de órdenes (R71F, diseño D4).</summary>
public interface IOrderBulkLoadStore
{
    /// <summary>Hay al menos un cliente, un vendedor y un producto sin descontinuar.</summary>
    Task<bool> HasSeedDataAsync(CancellationToken ct);

    Task<OrderSeedData> GetSeedDataAsync(CancellationToken ct);

    /// <summary>
    /// En una transacción: reparte las existencias (<see cref="OrderAllocation"/>), guarda órdenes,
    /// errores (hasta <paramref name="maxErrors"/> por carga) y avance. Devuelve los productos vendidos.
    /// </summary>
    Task<IReadOnlyCollection<int>> WriteBatchAsync(
        int bulkLoadId,
        int batchNumber,
        IReadOnlyList<OrderDraft> drafts,
        int maxErrors,
        CancellationToken ct);
}
