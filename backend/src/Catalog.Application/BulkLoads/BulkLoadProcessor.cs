using Catalog.Application.Categories;
using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>
/// Procesa una carga ya tomada, lote por lote, y deja el estado final (R05F, R23NF, S-18).
/// </summary>
public sealed class BulkLoadProcessor(
    ICategoryRepository categories,
    IProductGenerator generator,
    IBulkLoadWriter writer,
    TimeProvider clock)
{
    public async Task ProcessAsync(BulkLoad load, CancellationToken ct)
    {
        try
        {
            var servers = await categories.FindByNameAsync(BulkLoadCategories.ServersName, ct);
            var cloud = await categories.FindByNameAsync(BulkLoadCategories.CloudName, ct);
            if (servers is null || cloud is null)
            {
                await writer.FailAsync(
                    load.BulkLoadId,
                    clock.GetUtcNow().UtcDateTime,
                    CancellationToken.None);
                return;
            }

            var bulkLoadCategories = new BulkLoadCategories(servers.CategoryId, cloud.CategoryId);
            for (var i = load.ConfirmedBatches; i < load.TotalBatches; i++)
            {
                var size = Math.Min(load.BatchSize, load.Requested - i * load.BatchSize);
                var products = generator.Generate(size, load.BulkLoadId, bulkLoadCategories);
                await writer.WriteBatchAsync(load.BulkLoadId, products, ct);
            }

            await writer.CompleteAsync(load.BulkLoadId, clock.GetUtcNow().UtcDateTime, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            await writer.FailAsync(
                load.BulkLoadId,
                clock.GetUtcNow().UtcDateTime,
                CancellationToken.None);
            throw;
        }
    }
}
