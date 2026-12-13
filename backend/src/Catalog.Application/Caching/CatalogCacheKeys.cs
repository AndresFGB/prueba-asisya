namespace Catalog.Application.Caching;

/// <summary>Llaves de la caché (diseño D6): una por producto y una compartida por el listado.</summary>
public static class CatalogCacheKeys
{
    public const string Categories = "categories";

    public static string Product(int productId) => $"product:{productId}";
}
