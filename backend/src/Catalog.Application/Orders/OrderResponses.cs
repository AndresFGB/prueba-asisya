namespace Catalog.Application.Orders;

/// <summary>Fila del listado (R65F).</summary>
public sealed class OrderSummaryResponse
{
    public int OrderId { get; init; }

    public DateTime OrderDate { get; init; }

    public string Status { get; init; } = string.Empty;

    public int? CustomerId { get; init; }

    public string? CustomerName { get; init; }

    public int? EmployeeId { get; init; }

    public string? EmployeeName { get; init; }
}

/// <summary>Orden completa (R66F).</summary>
public sealed class OrderResponse
{
    public int OrderId { get; init; }

    public DateTime OrderDate { get; init; }

    public DateTime? RequiredDate { get; init; }

    public DateTime? ShippedDate { get; init; }

    public string Status { get; init; } = string.Empty;

    public int? CustomerId { get; init; }

    public string? CustomerName { get; init; }

    public int? EmployeeId { get; init; }

    public string? EmployeeName { get; init; }

    public int? ShipperId { get; init; }

    public string? ShipperName { get; init; }

    public decimal Freight { get; init; }

    public string? ShipName { get; init; }

    public string? ShipAddress { get; init; }

    public string? ShipCity { get; init; }

    public string? ShipRegion { get; init; }

    public string? ShipPostalCode { get; init; }

    public string? ShipCountry { get; init; }

    public IReadOnlyList<OrderLineResponse> Lines { get; init; } = [];

    public decimal Total { get; init; }
}

public sealed class OrderLineResponse
{
    public int ProductId { get; init; }

    public string? ProductName { get; init; }

    public decimal UnitPrice { get; init; }

    public short Quantity { get; init; }

    public decimal Discount { get; init; }

    public decimal LineTotal { get; init; }
}
