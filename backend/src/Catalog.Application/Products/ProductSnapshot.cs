using Catalog.Domain.Entities;

namespace Catalog.Application.Products;

/// <summary>Los datos editables de un producto en un momento, para la auditoría (R24F).</summary>
public sealed record ProductSnapshot(
    string ProductName,
    int? CategoryId,
    int? SupplierId,
    string? QuantityPerUnit,
    decimal? UnitPrice,
    short? UnitsInStock,
    short? UnitsOnOrder,
    short? ReorderLevel,
    bool? Discontinued)
{
    public static ProductSnapshot Of(Product product) =>
        new(
            product.ProductName,
            product.CategoryId,
            product.SupplierId,
            product.QuantityPerUnit,
            product.UnitPrice,
            product.UnitsInStock,
            product.UnitsOnOrder,
            product.ReorderLevel,
            product.Discontinued);
}
