using Catalog.Application.Categories;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Catalog.Application.BulkLoads;

/// <summary>
/// Procesa los lotes pendientes de una carga ya tomada y deja el estado final (R05F, R23NF, R24NF).
/// </summary>
public sealed class BulkLoadProcessor(
    ICategoryRepository categories,
    IProductGenerator generator,
    IRandomSourceFactory random,
    IBulkLoadWriter writer,
    IOptions<BulkLoadOptions> options,
    TimeProvider clock)
{
    public const string BatchFailed = "LoteFallido";
    public const string MissingCategories = "SinCategorias";

    public async Task ProcessAsync(BulkLoad load, CancellationToken ct)
    {
        var owner = load.ProcessedBy!;
        var servers = await categories.FindByNameAsync(BulkLoadCategories.ServersName, ct);
        var cloud = await categories.FindByNameAsync(BulkLoadCategories.CloudName, ct);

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

            if (servers is null || cloud is null)
            {
                await writer.FailBatchAsync(
                    batch, MissingCategories, "Faltan las categorías SERVIDORES y CLOUD.", ct);
                continue;
            }

            try
            {
                var products = Generate(load, batch, new(servers.CategoryId, cloud.CategoryId));
                await writer.WriteBatchAsync(batch, products, ct);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Los demás lotes se intentan. Si la base no responde, esto también falla y la carga
                // queda En proceso hasta que venza el arrendamiento (R24NF).
                await writer.FailBatchAsync(batch, BatchFailed, $"El lote falló: {exception.GetType().Name}.", ct);
            }
        }

        await writer.FinishAsync(load.BulkLoadId, owner, clock.GetUtcNow().UtcDateTime, ct);
    }

    private IReadOnlyList<Product> Generate(BulkLoad load, BulkBatch batch, BulkLoadCategories ids)
    {
        // Misma semilla y lote, mismos productos (R24NF).
        var seed = unchecked(((load.Seed ?? load.BulkLoadId) * 397) ^ batch.Number);
        var products = generator.Generate(batch.Size, load.BulkLoadId, ids, random.Create(seed));

        // Autoría y posición: el lote no deja un evento por producto (R08I, R22F).
        var createdAt = clock.GetUtcNow().UtcDateTime;
        for (var index = 0; index < products.Count; index++)
        {
            products[index].CreatedBy = load.RequestedBy;
            products[index].CreatedAt = createdAt;
            products[index].LoadPosition = batch.FirstRow + index;
        }

        return products;
    }
}
