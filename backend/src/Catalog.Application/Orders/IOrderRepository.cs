using Catalog.Domain.Entities;

namespace Catalog.Application.Orders;

public enum OrderPlacementStatus
{
    Placed,
    ProductNotFound,
    ProductDiscontinued,
    InsufficientStock,
}

/// <summary><see cref="ProductId"/> es el producto de la línea que falló.</summary>
public sealed record OrderPlacement(OrderPlacementStatus Status, int ProductId = 0);

public enum OrderChangeStatus
{
    Changed,
    NotFound,
    NotPending,
    StockOverflow,
}

public sealed record OrderListFilter(
    int Offset,
    int PageSize,
    int? CustomerId,
    int? EmployeeId,
    OrderStatus? Status,
    DateTime? FromUtc,
    DateTime? BeforeUtc);

public interface IOrderRepository
{
    /// <summary>
    /// En una sola transacción: descuenta existencias, toma el precio actual de cada producto y
    /// guarda la orden con sus líneas. Si una línea falla no cambia nada (R42NF, R43NF).
    /// </summary>
    Task<OrderPlacement> TryPlaceAsync(Order order, CancellationToken cancellationToken);

    /// <summary>Más recientes primero, con cliente y vendedor.</summary>
    Task<(IReadOnlyList<Order> Items, int TotalCount)> ListAsync(
        OrderListFilter filter,
        CancellationToken cancellationToken);

    /// <summary>Solo lectura, con cliente, vendedor, transportadora, líneas y productos.</summary>
    Task<Order?> FindAsync(int orderId, CancellationToken cancellationToken);

    Task<OrderChangeStatus> TryShipAsync(
        int orderId,
        int shipperId,
        DateTime shippedAtUtc,
        CancellationToken cancellationToken);

    /// <summary>Cancela y devuelve las existencias en una sola transacción (R68F).</summary>
    Task<OrderChangeStatus> TryCancelAsync(int orderId, CancellationToken cancellationToken);
}
