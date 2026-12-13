using Catalog.Application.Caching;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Catalog.Application.BulkLoads;

/// <summary>Procesa los lotes pendientes de una carga de órdenes (R71F, R23NF, R24NF).</summary>
public sealed class OrderBulkLoadProcessor(
    IOrderGenerator generator,
    IOrderBulkLoadStore store,
    IBulkLoadWriter writer,
    ICatalogCache cache,
    IOptions<BulkLoadOptions> options,
    TimeProvider clock)
{
    public async Task ProcessAsync(BulkLoad load, CancellationToken ct)
    {
        var owner = load.ProcessedBy!;
        var data = await store.GetSeedDataAsync(ct);
        var ready = data.CustomerIds.Count > 0 && data.EmployeeIds.Count > 0 && data.ProductIds.Count > 0;
        var now = clock.GetUtcNow().UtcDateTime;

        foreach (var number in load.PendingBatches())
        {
            var cancel = await writer.RenewLeaseAsync(
                load.BulkLoadId,
                owner,
                clock.GetUtcNow().UtcDateTime.AddSeconds(options.Value.LeaseSeconds),
                ct);
            if (cancel is null)
            {
                return;
            }

            if (cancel.Value)
            {
                break;
            }

            var batch = new BulkBatch(
                load.BulkLoadId,
                owner,
                number,
                load.FirstRowOf(number),
                load.SizeOf(number),
                options.Value.MaxErrors);

            if (!ready)
            {
                await writer.FailBatchAsync(
                    batch, "SinDatosDeVenta", "Faltan clientes, vendedores o productos.", ct);
                continue;
            }

            try
            {
                var drafts = generator.Generate(batch.Size, batch.FirstRow, data, now);
                var sold = await store.WriteBatchAsync(batch, drafts, ct);

                // Las existencias cambiaron: el detalle en caché queda viejo (R36NF).
                foreach (var productId in sold)
                {
                    cache.Remove(CatalogCacheKeys.Product(productId));
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                await writer.FailBatchAsync(
                    batch, BulkLoadProcessor.BatchFailed, $"El lote falló: {exception.GetType().Name}.", ct);
            }
        }

        await writer.FinishAsync(load.BulkLoadId, owner, clock.GetUtcNow().UtcDateTime, ct);
    }
}
