using Catalog.Application.Orders;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Catalog.Infrastructure.Persistence;

/// <summary>
/// Órdenes y existencias en una sola transacción (R42NF). Las filas de Products se recorren por
/// identificador para que dos transacciones no se bloqueen entre sí.
/// </summary>
public class OrderRepository(CatalogDbContext context) : IOrderRepository
{
    public async Task<OrderPlacement> TryPlaceAsync(Order order, CancellationToken cancellationToken)
    {
        // Sin confirmar, al salir se deshace todo.
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        foreach (var detail in order.Details.OrderBy(detail => detail.ProductId))
        {
            var product = context.Products.Where(candidate => candidate.ProductId == detail.ProductId);

            // R43NF: solo resta si alcanzan.
            var updated = await product
                .Where(candidate => candidate.UnitsInStock >= detail.Quantity && candidate.Discontinued != true)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        candidate => candidate.UnitsInStock,
                        candidate => (short?)(candidate.UnitsInStock - detail.Quantity)),
                    cancellationToken);

            var current = await product.AsNoTracking()
                .Select(candidate => new { candidate.UnitPrice, candidate.Discontinued })
                .SingleOrDefaultAsync(cancellationToken);

            if (updated == 0 || current is null)
            {
                var status = current switch
                {
                    null => OrderPlacementStatus.ProductNotFound,
                    { Discontinued: true } => OrderPlacementStatus.ProductDiscontinued,
                    _ => OrderPlacementStatus.InsufficientStock,
                };
                return new(status, detail.ProductId);
            }

            detail.UnitPrice = current.UnitPrice ?? 0m;
        }

        context.Orders.Add(order);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(OrderPlacementStatus.Placed);
    }

    public async Task<(IReadOnlyList<Order> Items, int TotalCount)> ListAsync(
        OrderListFilter filter,
        CancellationToken cancellationToken)
    {
        var query = context.Orders.AsNoTracking();

        if (filter.CustomerId is { } customerId)
        {
            query = query.Where(order => order.CustomerId == customerId);
        }

        if (filter.EmployeeId is { } employeeId)
        {
            query = query.Where(order => order.EmployeeId == employeeId);
        }

        if (filter.Status is { } status)
        {
            query = query.Where(order => order.Status == status);
        }

        if (filter.FromUtc is { } from)
        {
            query = query.Where(order => order.OrderDate >= from);
        }

        if (filter.BeforeUtc is { } before)
        {
            query = query.Where(order => order.OrderDate < before);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(order => order.Customer)
            .Include(order => order.Employee)
            .OrderByDescending(order => order.OrderDate)
            .ThenByDescending(order => order.OrderId)
            .Skip(filter.Offset)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Order?> FindAsync(int orderId, CancellationToken cancellationToken) =>
        context.Orders.AsNoTracking()
            .Include(order => order.Customer)
            .Include(order => order.Employee)
            .Include(order => order.Shipper)
            .Include(order => order.Details)
            .ThenInclude(detail => detail.Product)
            .SingleOrDefaultAsync(order => order.OrderId == orderId, cancellationToken);

    public async Task<OrderChangeStatus> TryShipAsync(
        int orderId,
        int shipperId,
        DateTime shippedAtUtc,
        CancellationToken cancellationToken)
    {
        var updated = await Pending(orderId).ExecuteUpdateAsync(
            setters => setters
                .SetProperty(order => order.Status, OrderStatus.Despachada)
                .SetProperty(order => order.ShipVia, shipperId)
                .SetProperty(order => order.ShippedDate, shippedAtUtc),
            cancellationToken);

        return updated > 0 ? OrderChangeStatus.Changed : await WhyNotAsync(orderId, cancellationToken);
    }

    public async Task<OrderChangeStatus> TryCancelAsync(int orderId, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // El cambio de estado bloquea la orden: despachar y cancelar a la vez, solo uno gana.
        var updated = await Pending(orderId).ExecuteUpdateAsync(
            setters => setters.SetProperty(order => order.Status, OrderStatus.Cancelada),
            cancellationToken);

        if (updated == 0)
        {
            return await WhyNotAsync(orderId, cancellationToken);
        }

        var details = await context.OrderDetails.AsNoTracking()
            .Where(detail => detail.OrderId == orderId)
            .OrderBy(detail => detail.ProductId)
            .ToListAsync(cancellationToken);

        try
        {
            foreach (var detail in details)
            {
                await context.Products
                    .Where(product => product.ProductId == detail.ProductId)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            product => product.UnitsInStock,
                            product => (short?)((product.UnitsInStock ?? 0) + detail.Quantity)),
                        cancellationToken);
            }
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.NumericValueOutOfRange)
        {
            return OrderChangeStatus.StockOverflow;
        }

        await transaction.CommitAsync(cancellationToken);

        return OrderChangeStatus.Changed;
    }

    private IQueryable<Order> Pending(int orderId) =>
        context.Orders.Where(order => order.OrderId == orderId && order.Status == OrderStatus.Pendiente);

    private async Task<OrderChangeStatus> WhyNotAsync(int orderId, CancellationToken cancellationToken) =>
        await context.Orders.AnyAsync(order => order.OrderId == orderId, cancellationToken)
            ? OrderChangeStatus.NotPending
            : OrderChangeStatus.NotFound;
}
