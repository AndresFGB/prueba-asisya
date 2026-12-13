namespace Catalog.Application.Reports;

/// <summary>Desde incluido y hasta excluido; sin valor, sin límite.</summary>
public sealed record SalesPeriod(DateTime? FromUtc, DateTime? BeforeUtc);

/// <summary>Agregados de las órdenes no canceladas, calculados en la base (R69F, R70F, R44NF).</summary>
public interface IReportRepository
{
    /// <summary>Más unidades primero.</summary>
    Task<IReadOnlyList<TopProductResponse>> TopProductsAsync(
        SalesPeriod period,
        int? categoryId,
        int? supplierId,
        int top,
        CancellationToken cancellationToken);

    /// <summary>Mayor total primero.</summary>
    Task<IReadOnlyList<EmployeeSalesResponse>> SalesByEmployeeAsync(
        SalesPeriod period,
        CancellationToken cancellationToken);
}
