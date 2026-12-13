using Catalog.Application.Options;
using Microsoft.Extensions.Options;

namespace Catalog.Application.Reports;

/// <summary>Reportes de ventas (R69F, R70F).</summary>
public sealed class ReportService(IReportRepository reports, IOptions<PaginationOptions> pagination)
{
    /// <summary>Null si se piden más productos que el máximo configurado.</summary>
    public async Task<IReadOnlyList<TopProductResponse>?> TopProductsAsync(
        TopProductsQuery query,
        CancellationToken cancellationToken) =>
        query.Top > pagination.Value.MaxPageSize
            ? null
            : await reports.TopProductsAsync(
                Period(query),
                query.CategoryId,
                query.SupplierId,
                query.Top,
                cancellationToken);

    public Task<IReadOnlyList<EmployeeSalesResponse>> SalesByEmployeeAsync(
        SalesPeriodQuery query,
        CancellationToken cancellationToken) =>
        reports.SalesByEmployeeAsync(Period(query), cancellationToken);

    private static SalesPeriod Period(SalesPeriodQuery query) =>
        new(
            query.From is { } from ? StartOfDay(from) : null,
            // El último día representable no tiene siguiente: no acota.
            query.To is { } to && to < DateOnly.MaxValue ? StartOfDay(to.AddDays(1)) : null);

    private static DateTime StartOfDay(DateOnly day) => day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}
