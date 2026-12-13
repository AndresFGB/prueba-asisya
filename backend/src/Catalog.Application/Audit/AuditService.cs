using Catalog.Application.Options;
using Catalog.Application.Products;
using Microsoft.Extensions.Options;

namespace Catalog.Application.Audit;

/// <summary>Consulta de la auditoría (R27F).</summary>
public sealed class AuditService(IAuditRepository audit, IOptions<PaginationOptions> pagination)
{
    /// <summary>Null si el tamaño de página supera el máximo configurado.</summary>
    public async Task<PagedResponse<AuditResponse>?> ListAsync(AuditQuery query, CancellationToken cancellationToken)
    {
        if (query.PageSize > pagination.Value.MaxPageSize)
        {
            return null;
        }

        var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset > int.MaxValue)
        {
            return new PagedResponse<AuditResponse> { Page = query.Page, PageSize = query.PageSize };
        }

        var (items, totalCount) = await audit.ListAsync(
            new AuditFilter(
                (int)offset,
                query.PageSize,
                AuditQuery.Match(AuditActions.All, query.Action),
                AuditQuery.Match(AuditEntities.All, query.EntityType),
                query.From is { } from ? StartOfDay(from) : null,
                // El último día representable no tiene siguiente: no acota.
                query.To is { } to && to < DateOnly.MaxValue ? StartOfDay(to.AddDays(1)) : null),
            cancellationToken);

        return new PagedResponse<AuditResponse>
        {
            Items = [.. items.Select(log => log.ToResponse())],
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)(((long)totalCount + query.PageSize - 1) / query.PageSize),
        };
    }

    private static DateTime StartOfDay(DateOnly day) => day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}
