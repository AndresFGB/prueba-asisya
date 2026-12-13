using Catalog.Application.Caching;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Catalog.Application.BulkLoads;

/// <summary>Procesa una carga de órdenes, lote por lote, y deja el estado final (R71F, R23NF).</summary>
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
        try
        {
            var data = await store.GetSeedDataAsync(ct);
            if (data.CustomerIds.Count == 0 || data.EmployeeIds.Count == 0 || data.ProductIds.Count == 0)
            {
                await FailAsync(load);
                return;
            }

            var now = clock.GetUtcNow().UtcDateTime;
            for (var i = load.ConfirmedBatches; i < load.TotalBatches; i++)
            {
                var first = i * load.BatchSize;
                var size = Math.Min(load.BatchSize, load.Requested - first);
                var drafts = generator.Generate(size, first + 1, data, now);
                var sold = await store.WriteBatchAsync(
                    load.BulkLoadId,
                    i + 1,
                    drafts,
                    options.Value.MaxErrors,
                    ct);

                // Las existencias cambiaron: el detalle en caché queda viejo (R36NF).
                foreach (var productId in sold)
                {
                    cache.Remove(CatalogCacheKeys.Product(productId));
                }
            }

            await writer.CompleteAsync(load.BulkLoadId, clock.GetUtcNow().UtcDateTime, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            await FailAsync(load);
            throw;
        }
    }

    private Task FailAsync(BulkLoad load) =>
        writer.FailAsync(load.BulkLoadId, clock.GetUtcNow().UtcDateTime, CancellationToken.None);
}
