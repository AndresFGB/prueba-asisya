using Catalog.Application.Caching;
using Catalog.Application.Customers;
using Catalog.Application.Employees;
using Catalog.Application.Options;
using Catalog.Application.Products;
using Catalog.Application.Shippers;
using Microsoft.Extensions.Options;

namespace Catalog.Application.Orders;

/// <summary>Registro, consulta y ciclo de vida de las órdenes (R64F–R68F).</summary>
public sealed class OrderService(
    IOrderRepository orders,
    ICustomerRepository customers,
    IEmployeeRepository employees,
    IShipperRepository shippers,
    ICatalogCache cache,
    IOptions<PaginationOptions> pagination,
    TimeProvider clock)
{
    public async Task<OrderWriteResult> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        // No hay borrado de clientes ni de empleados: la existencia no cambia entre esto y el guardado.
        if (await customers.FindByIdAsync(request.CustomerId!.Value, cancellationToken) is null)
        {
            return new(OrderWriteStatus.CustomerNotFound);
        }

        if (await employees.FindByIdAsync(request.EmployeeId!.Value, cancellationToken) is null)
        {
            return new(OrderWriteStatus.EmployeeNotFound);
        }

        var order = request.ToOrder(clock.GetUtcNow().UtcDateTime);
        var placement = await orders.TryPlaceAsync(order, cancellationToken);

        if (placement.Status != OrderPlacementStatus.Placed)
        {
            var status = placement.Status switch
            {
                OrderPlacementStatus.ProductNotFound => OrderWriteStatus.ProductNotFound,
                OrderPlacementStatus.ProductDiscontinued => OrderWriteStatus.ProductDiscontinued,
                _ => OrderWriteStatus.InsufficientStock,
            };
            return new(status, ProductId: placement.ProductId);
        }

        ForgetProducts(order.Details.Select(detail => detail.ProductId));

        return await SavedAsync(order.OrderId, cancellationToken);
    }

    /// <summary>Página del listado, o null si el tamaño supera el máximo configurado.</summary>
    public async Task<PagedResponse<OrderSummaryResponse>?> ListAsync(
        OrderListQuery query,
        CancellationToken cancellationToken)
    {
        if (query.PageSize > pagination.Value.MaxPageSize)
        {
            return null;
        }

        var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset > int.MaxValue)
        {
            return new PagedResponse<OrderSummaryResponse> { Page = query.Page, PageSize = query.PageSize };
        }

        _ = OrderListQuery.TryParseStatus(query.Status, out var status);

        var (items, totalCount) = await orders.ListAsync(
            new OrderListFilter(
                (int)offset,
                query.PageSize,
                query.CustomerId,
                query.EmployeeId,
                status,
                query.From is { } from ? StartOfDay(from) : null,
                // El último día representable no tiene siguiente: no acota.
                query.To is { } to && to < DateOnly.MaxValue ? StartOfDay(to.AddDays(1)) : null),
            cancellationToken);

        return new PagedResponse<OrderSummaryResponse>
        {
            Items = [.. items.Select(order => order.ToSummary())],
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)(((long)totalCount + query.PageSize - 1) / query.PageSize),
        };
    }

    public async Task<OrderResponse?> GetAsync(int orderId, CancellationToken cancellationToken) =>
        (await orders.FindAsync(orderId, cancellationToken))?.ToResponse();

    public async Task<OrderWriteResult> ShipAsync(
        int orderId,
        ShipOrderRequest request,
        CancellationToken cancellationToken)
    {
        var shipperId = request.ShipperId!.Value;
        if (await shippers.FindByIdAsync(shipperId, cancellationToken) is null)
        {
            return new(OrderWriteStatus.ShipperNotFound);
        }

        var change = await orders.TryShipAsync(orderId, shipperId, clock.GetUtcNow().UtcDateTime, cancellationToken);

        return change == OrderChangeStatus.Changed
            ? await SavedAsync(orderId, cancellationToken)
            : Failed(change);
    }

    public async Task<OrderWriteResult> CancelAsync(int orderId, CancellationToken cancellationToken)
    {
        var change = await orders.TryCancelAsync(orderId, cancellationToken);
        if (change != OrderChangeStatus.Changed)
        {
            return Failed(change);
        }

        var result = await SavedAsync(orderId, cancellationToken);
        ForgetProducts(result.Order!.Lines.Select(line => line.ProductId));

        return result;
    }

    private static DateTime StartOfDay(DateOnly day) => day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    private static OrderWriteResult Failed(OrderChangeStatus change) =>
        new(change switch
        {
            OrderChangeStatus.NotFound => OrderWriteStatus.OrderNotFound,
            OrderChangeStatus.StockOverflow => OrderWriteStatus.StockOverflow,
            _ => OrderWriteStatus.NotPending,
        });

    private async Task<OrderWriteResult> SavedAsync(int orderId, CancellationToken cancellationToken) =>
        new(OrderWriteStatus.Saved, await GetAsync(orderId, cancellationToken));

    /// <summary>Las existencias cambiaron: el detalle en caché queda viejo (R36NF).</summary>
    private void ForgetProducts(IEnumerable<int> productIds)
    {
        foreach (var productId in productIds)
        {
            cache.Remove(CatalogCacheKeys.Product(productId));
        }
    }
}
