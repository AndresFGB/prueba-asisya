namespace Catalog.Domain.Entities;

/// <summary>
/// Empresa que surte productos (ED-07, R11I). Tabla Suppliers del modelo; en la entrega 1
/// existe sin endpoints (S-03).
/// </summary>
public class Supplier
{
    public int SupplierId { get; set; }

    /// <summary>Nombre de la empresa; obligatorio, hasta 40 caracteres (I1).</summary>
    public string CompanyName { get; set; } = string.Empty;

    public string? ContactName { get; set; }

    public string? ContactTitle { get; set; }

    public string? Address { get; set; }

    public string? City { get; set; }

    public string? Region { get; set; }

    /// <summary>Código postal; hasta 10 caracteres (I2).</summary>
    public string? PostalCode { get; set; }

    public string? Country { get; set; }

    public string? Phone { get; set; }

    public string? Fax { get; set; }

    public string? HomePage { get; set; }

    public ICollection<Product> Products { get; set; } = [];
}
