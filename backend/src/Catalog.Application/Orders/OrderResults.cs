namespace Catalog.Application.Orders;

public enum OrderWriteStatus
{
    Saved,
    OrderNotFound,
    CustomerNotFound,
    EmployeeNotFound,
    ProductNotFound,
    ShipperNotFound,
    ProductDiscontinued,
    InsufficientStock,
    NotPending,
    StockOverflow,
}

/// <summary><see cref="Order"/> solo acompaña a <c>Saved</c>; <see cref="ProductId"/>, a los fallos de línea.</summary>
public sealed record OrderWriteResult(OrderWriteStatus Status, OrderResponse? Order = null, int ProductId = 0);
