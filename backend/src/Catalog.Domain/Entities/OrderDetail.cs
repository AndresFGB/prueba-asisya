namespace Catalog.Domain.Entities;

/// <summary>Línea de una orden (ED-12, R16I). Tabla Order Details del modelo.</summary>
public class OrderDetail
{
    public int OrderId { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    /// <summary>Precio al momento de la venta (histórico).</summary>
    public decimal UnitPrice { get; set; }

    public short Quantity { get; set; }

    /// <summary>Entre 0 y 1.</summary>
    public decimal Discount { get; set; }

    public decimal LineTotal => Quantity * UnitPrice * (1 - Discount);
}
