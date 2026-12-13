namespace Catalog.Domain.Entities;

/// <summary>Empresa o persona que compra (ED-08, R12I). Tabla Customers del modelo.</summary>
public class Customer
{
    /// <summary>Entero generado, no el código de 5 letras del Northwind original (S-22).</summary>
    public int CustomerId { get; set; }

    /// <summary>Nombre de la empresa o persona; obligatorio, hasta 40 caracteres (I2).</summary>
    public string CompanyName { get; set; } = string.Empty;

    public string? ContactName { get; set; }

    public string? ContactTitle { get; set; }

    public string? Address { get; set; }

    public string? City { get; set; }

    public string? Region { get; set; }

    public string? PostalCode { get; set; }

    public string? Country { get; set; }

    public string? Phone { get; set; }

    public string? Fax { get; set; }
}
