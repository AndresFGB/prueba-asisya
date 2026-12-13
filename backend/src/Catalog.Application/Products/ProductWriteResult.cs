namespace Catalog.Application.Products;

public enum ProductWriteStatus
{
    Saved,
    ProductNotFound,
    CategoryNotFound,
    SupplierNotFound,
}

/// <summary>Resultado de crear o actualizar; <see cref="Product"/> solo acompaña a <c>Saved</c>.</summary>
public sealed record ProductWriteResult(ProductWriteStatus Status, ProductResponse? Product = null);
