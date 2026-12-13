using Catalog.Application.Reports;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

public class ReportRepository(CatalogDbContext context) : IReportRepository
{
    public async Task<IReadOnlyList<TopProductResponse>> TopProductsAsync(
        SalesPeriod period,
        int? categoryId,
        int? supplierId,
        int top,
        CancellationToken cancellationToken)
    {
        var products = context.Products.AsNoTracking();

        if (categoryId is { } category)
        {
            products = products.Where(product => product.CategoryId == category);
        }

        if (supplierId is { } supplier)
        {
            products = products.Where(product => product.SupplierId == supplier);
        }

        var rows = await (
                from detail in context.OrderDetails
                join order in Sales(period) on detail.OrderId equals order.OrderId
                join product in products on detail.ProductId equals product.ProductId
                group detail by new { product.ProductId, product.ProductName } into sold
                select new
                {
                    sold.Key.ProductId,
                    sold.Key.ProductName,
                    Units = sold.Sum(detail => (long)detail.Quantity),
                })
            .OrderByDescending(row => row.Units)
            .ThenBy(row => row.ProductId)
            .Take(top)
            .ToListAsync(cancellationToken);

        return [.. rows.Select(row => new TopProductResponse(row.ProductId, row.ProductName, row.Units))];
    }

    public async Task<IReadOnlyList<EmployeeSalesResponse>> SalesByEmployeeAsync(
        SalesPeriod period,
        CancellationToken cancellationToken)
    {
        var rows = await (
                from order in Sales(period)
                join employee in context.Employees on order.EmployeeId equals (int?)employee.EmployeeId
                join detail in context.OrderDetails on order.OrderId equals detail.OrderId
                group new { order.OrderId, detail.Quantity, detail.UnitPrice, detail.Discount }
                    by new { employee.EmployeeId, employee.FirstName, employee.LastName } into sales
                select new
                {
                    sales.Key.EmployeeId,
                    sales.Key.FirstName,
                    sales.Key.LastName,
                    Orders = sales.Select(line => line.OrderId).Distinct().Count(),
                    Total = sales.Sum(line => line.Quantity * line.UnitPrice * (1 - line.Discount)),
                })
            .OrderByDescending(row => row.Total)
            .ThenBy(row => row.EmployeeId)
            .ToListAsync(cancellationToken);

        return
        [
            .. rows.Select(row => new EmployeeSalesResponse(
                row.EmployeeId,
                $"{row.FirstName} {row.LastName}",
                row.Orders,
                row.Total)),
        ];
    }

    /// <summary>Las canceladas no son ventas.</summary>
    private IQueryable<Order> Sales(SalesPeriod period)
    {
        var orders = context.Orders.AsNoTracking().Where(order => order.Status != OrderStatus.Cancelada);

        if (period.FromUtc is { } from)
        {
            orders = orders.Where(order => order.OrderDate >= from);
        }

        if (period.BeforeUtc is { } before)
        {
            orders = orders.Where(order => order.OrderDate < before);
        }

        return orders;
    }
}
