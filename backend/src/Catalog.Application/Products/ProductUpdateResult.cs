namespace Catalog.Application.Products;

public enum ProductUpdateStatus
{
    Updated,
    ProductNotFound,
    CategoryNotFound,
}

public sealed record ProductUpdateResult(ProductUpdateStatus Status, ProductResponse? Product = null);
