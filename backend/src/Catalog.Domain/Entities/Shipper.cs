namespace Catalog.Domain.Entities;

/// <summary>Empresa que envía las órdenes (ED-10, R14I). Tabla Shippers del modelo.</summary>
public class Shipper
{
    public int ShipperId { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public string? Phone { get; set; }
}
