namespace Catalog.Domain.Entities;

/// <summary>Venta registrada (ED-11, R15I). Tabla Orders del modelo, más el estado (S-24).</summary>
public class Order
{
    public int OrderId { get; set; }

    /// <summary>Opcional en la base de datos, obligatorio en la API (S-23).</summary>
    public int? CustomerId { get; set; }

    public Customer? Customer { get; set; }

    /// <summary>Vendedor; opcional en la base de datos, obligatorio en la API (S-23).</summary>
    public int? EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public DateTime OrderDate { get; set; }

    public DateTime? RequiredDate { get; set; }

    public DateTime? ShippedDate { get; set; }

    /// <summary>Transportadora; se asigna al despachar.</summary>
    public int? ShipVia { get; set; }

    public Shipper? Shipper { get; set; }

    public decimal Freight { get; set; }

    public string? ShipName { get; set; }

    public string? ShipAddress { get; set; }

    public string? ShipCity { get; set; }

    public string? ShipRegion { get; set; }

    public string? ShipPostalCode { get; set; }

    public string? ShipCountry { get; set; }

    public OrderStatus Status { get; set; }

    public ICollection<OrderDetail> Details { get; set; } = [];

    /// <summary>Suma de las líneas; no incluye el flete (R66F).</summary>
    public decimal Total => Details.Sum(detail => detail.LineTotal);
}
