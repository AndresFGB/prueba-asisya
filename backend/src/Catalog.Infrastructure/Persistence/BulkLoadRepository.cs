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
}
