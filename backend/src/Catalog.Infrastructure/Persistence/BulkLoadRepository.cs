using Catalog.Application.BulkLoads;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

public class BulkLoadRepository(CatalogDbContext context) : IBulkLoadRepository
{
    public async Task AddAsync(BulkLoad load, CancellationToken ct)
    {
        context.BulkLoads.Add(load);
        await context.SaveChangesAsync(ct);
    }

    public Task<BulkLoad?> FindAsync(int bulkLoadId, CancellationToken ct) =>
        context.BulkLoads.AsNoTracking()
            .SingleOrDefaultAsync(load => load.BulkLoadId == bulkLoadId, ct);

    public async Task<IReadOnlyList<BulkLoadError>> ListErrorsAsync(int bulkLoadId, CancellationToken ct) =>
        await context.BulkLoadErrors.AsNoTracking()
            .Where(error => error.BulkLoadId == bulkLoadId)
            .OrderBy(error => error.Position)
            .ToListAsync(ct);

    public async Task<(IReadOnlyList<BulkLoad> Items, int TotalCount)> ListAsync(
        int offset,
        int pageSize,
        CancellationToken ct)
    {
        var totalCount = await context.BulkLoads.CountAsync(ct);
        var items = await context.BulkLoads.AsNoTracking()
            .OrderByDescending(load => load.BulkLoadId)
            .Skip(offset)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<bool> TryCancelAsync(int bulkLoadId, DateTime nowUtc, CancellationToken ct)
    {
        var load = context.BulkLoads.Where(candidate => candidate.BulkLoadId == bulkLoadId);

        var pending = await load
            .Where(candidate => candidate.Status == BulkLoadStatus.Pendiente)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(candidate => candidate.Status, BulkLoadStatus.Cancelada)
                    .SetProperty(candidate => candidate.CancelRequested, true)
                    .SetProperty(candidate => candidate.FinishedAt, nowUtc),
                ct);
        if (pending > 0)
        {
            return true;
        }

        return await load
            .Where(candidate => candidate.Status == BulkLoadStatus.EnProceso)
            .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.CancelRequested, true), ct) > 0;
    }

    public async Task<bool> TryRetryAsync(int bulkLoadId, CancellationToken ct)
    {
        var target = context.BulkLoads.Where(load => load.BulkLoadId == bulkLoadId);

        // La primera sentencia bloquea la fila hasta confirmar: la cola la salta mientras tanto.
        var reopened = await target
            .Where(load => BulkLoad.Retryable.Contains(load.Status))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(load => load.Status, BulkLoadStatus.EnProceso)
                    .SetProperty(load => load.ProcessedBy, (string?)null)
                    .SetProperty(load => load.LeaseUntil, (DateTime?)null)
                    .SetProperty(load => load.FinishedAt, (DateTime?)null)
                    .SetProperty(load => load.CancelRequested, false),
                ct);
        if (reopened == 0)
        {
            return false;
        }

        var current = await target.AsNoTracking().SingleAsync(ct);
        var pending = current.PendingBatches().ToList();
        var failed = Math.Max(0, current.Failed - pending.Sum(current.SizeOf));

        await target.ExecuteUpdateAsync(setters => setters.SetProperty(load => load.Failed, failed), ct);
        await context.BulkLoadErrors
            .Where(error => error.BulkLoadId == bulkLoadId && pending.Contains(error.BatchNumber))
            .ExecuteDeleteAsync(ct);

        return true;
    }

    public async Task<BulkLoadUndo?> TryUndoAsync(
        int bulkLoadId,
        int? userId,
        DateTime nowUtc,
        CancellationToken ct)
    {
        var undone = await context.BulkLoads
            .Where(load => load.BulkLoadId == bulkLoadId
                && load.Target == BulkLoadTarget.Productos
                && BulkLoad.Undoable.Contains(load.Status))
            .ExecuteUpdateAsync(setters => setters.SetProperty(load => load.Status, BulkLoadStatus.Deshecha), ct);
        if (undone == 0)
        {
            return null;
        }

        // En el mismo orden que las ventas, para no cruzarse; después no entra ninguna venta nueva.
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM \"Products\" WHERE \"BulkLoadId\" = {bulkLoadId} ORDER BY \"ProductId\" FOR UPDATE",
            ct);

        var products = context.Products.Where(product => product.BulkLoadId == bulkLoadId);
        var sold = products.Where(product => context.OrderDetails.Any(detail => detail.ProductId == product.ProductId));
        var unsold = products.Where(product => !context.OrderDetails.Any(detail => detail.ProductId == product.ProductId));

        var discontinuedIds = await sold.Select(product => product.ProductId).ToListAsync(ct);
        var deletedIds = await unsold.Select(product => product.ProductId).ToListAsync(ct);

        await sold.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(product => product.Discontinued, true)
                .SetProperty(product => product.UpdatedBy, userId)
                .SetProperty(product => product.UpdatedAt, nowUtc),
            ct);
        await unsold.ExecuteDeleteAsync(ct);

        return new(deletedIds, discontinuedIds);
    }
}
