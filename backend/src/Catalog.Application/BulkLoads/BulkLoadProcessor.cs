using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Catalog.Application.BulkLoads;

/// <summary>
/// Procesa los lotes pendientes de una carga ya tomada y deja el estado final (R05F, R23NF, R24NF).
/// </summary>
public sealed class BulkLoadProcessor(
    IEnumerable<IProductSource> sources,
    IBulkLoadWriter writer,
    IOptions<BulkLoadOptions> options,
    TimeProvider clock)
{
    public const string BatchFailed = "LoteFallido";

    public async Task ProcessAsync(BulkLoad load, CancellationToken ct)
    {
        var owner = load.ProcessedBy!;
        await using var reader = sources.Single(source => source.Source == load.Source).Open(load);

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

            try
            {
                var read = await reader.ReadAsync(number, ct);
                Sign(load, read.Products);
                await writer.WriteBatchAsync(batch, read.Products, read.Rejected, ct);
            }
            catch (ProductSourceException exception)
            {
                await writer.FailBatchAsync(batch, exception.Code, exception.Message, ct);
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

    /// <summary>Autoría: el lote no deja un evento por producto (R08I, R22F).</summary>
    private void Sign(BulkLoad load, IReadOnlyList<Product> products)
    {
        var createdAt = clock.GetUtcNow().UtcDateTime;
        foreach (var product in products)
        {
            product.CreatedBy = load.RequestedBy;
            product.CreatedAt = createdAt;
        }
    }
}
