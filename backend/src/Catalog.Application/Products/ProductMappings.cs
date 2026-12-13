using Catalog.Domain.Entities;

namespace Catalog.Application.Products;

public static class ProductMappings
{
    public static Product ToProduct(this ProductRequest request)
    {
        var product = new Product();
        request.ApplyTo(product);
        return product;
    }

    /// <summary>
    /// Copia los campos editables; los números omitidos toman 0 y el indicador, falso (R04F).
    /// No toca el identificador. Sin proveedor, queda vacío (R57F).
    /// </summary>
    public static void ApplyTo(this ProductRequest request, Product product)
    {
        product.ProductName = request.ProductName.Trim();
        product.CategoryId = request.CategoryId;
        product.SupplierId = request.SupplierId;
        product.QuantityPerUnit = request.QuantityPerUnit;
        product.UnitPrice = request.UnitPrice ?? 0m;
        product.UnitsInStock = request.UnitsInStock ?? 0;
        product.UnitsOnOrder = request.UnitsOnOrder ?? 0;
        product.ReorderLevel = request.ReorderLevel ?? 0;
        product.Discontinued = request.Discontinued ?? false;
    }

    /// <summary>
    /// La categoría y el proveedor llegan aparte: asignarlos a la entidad nueva haría que se intentaran insertar.
    /// </summary>
    public static ProductResponse ToResponse(this Product product, Category? category, Supplier? supplier) =>
        new()
        {
            ProductId = product.ProductId,
            ProductName = product.ProductName,
            CategoryId = product.CategoryId,
            CategoryName = category?.CategoryName,
            CategoryPicture = category?.Picture,
            SupplierId = product.SupplierId,
            SupplierName = supplier?.CompanyName,
            QuantityPerUnit = product.QuantityPerUnit,
            UnitPrice = product.UnitPrice,
            UnitsInStock = product.UnitsInStock,
            UnitsOnOrder = product.UnitsOnOrder,
            ReorderLevel = product.ReorderLevel,
            Discontinued = product.Discontinued,
            Version = product.Version,
        };
}
