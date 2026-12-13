namespace Catalog.Application.BulkLoads;

/// <summary>Persistencia de la generación de órdenes (R71F, diseño D4).</summary>
public interface IOrderBulkLoadStore
{
    /// <summary>Hay al menos un cliente, un vendedor y un producto sin descontinuar.</summary>
    Task<bool> HasSeedDataAsync(CancellationToken ct);

    Task<OrderSeedData> GetSeedDataAsync(CancellationToken ct);

    /// <summary>
    /// En una transacción: reparte las existencias (<see cref="OrderAllocation"/>), guarda órdenes,
    /// errores y avance. Devuelve los productos vendidos; vacío si el lote ya estaba confirmado.
    /// </summary>
    Task<IReadOnlyCollection<int>> WriteBatchAsync(
        BulkBatch batch,
        IReadOnlyList<OrderDraft> drafts,
        CancellationToken ct);
}
