using Catalog.Application.Audit;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

public class AuditRepository(CatalogDbContext context) : IAuditRepository
{
    public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> ListAsync(
        AuditFilter filter,
        CancellationToken cancellationToken)
    {
        var query = context.AuditLogs.AsNoTracking();

        if (filter.Action is { } action)
        {
            query = query.Where(log => log.Action == action);
        }

        if (filter.EntityType is { } entityType)
        {
            query = query.Where(log => log.EntityType == entityType);
        }

        if (filter.FromUtc is { } from)
        {
            query = query.Where(log => log.OccurredAt >= from);
        }

        if (filter.BeforeUtc is { } before)
        {
            query = query.Where(log => log.OccurredAt < before);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(log => log.OccurredAt)
            .ThenByDescending(log => log.AuditId)
            .Skip(filter.Offset)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
