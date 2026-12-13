namespace Catalog.Application.Products;

/// <summary>Producto con el nombre y la imagen de su categoría (R11F).</summary>
public sealed class ProductResponse
{
    public int ProductId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public int? CategoryId { get; init; }

    public string? CategoryName { get; init; }

    public string? CategoryPicture { get; init; }

    public int? SupplierId { get; init; }

    public string? SupplierName { get; init; }

    public string? QuantityPerUnit { get; init; }

    public decimal? UnitPrice { get; init; }

    public short? UnitsInStock { get; init; }

    public short? UnitsOnOrder { get; init; }

    public short? ReorderLevel { get; init; }

    public bool? Discontinued { get; init; }

    /// <summary>Se devuelve al actualizar (R39F).</summary>
    public uint Version { get; init; }
}
