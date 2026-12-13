namespace Catalog.Application.Products;

/// <summary>Campo de orden del listado (R36F).</summary>
public enum ProductSortField
{
    ProductId,
    Name,
    Price,
}

/// <summary>Sentido del orden del listado (R36F).</summary>
public enum ProductSortDirection
{
    Ascending,
    Descending,
}

/// <summary>
/// Traducción de <c>sortBy</c> y <c>sortDirection</c> por lista cerrada (diseño D2): enlazar los
/// enums directamente aceptaría números y valores fuera del contrato.
/// </summary>
public static class ProductSorting
{
    public static bool TryParseField(string? value, out ProductSortField field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            field = ProductSortField.ProductId;
            return true;
        }

        var text = value.Trim();
        if (string.Equals(text, "name", StringComparison.OrdinalIgnoreCase))
        {
            field = ProductSortField.Name;
            return true;
        }

        if (string.Equals(text, "price", StringComparison.OrdinalIgnoreCase))
        {
            field = ProductSortField.Price;
            return true;
        }

        field = ProductSortField.ProductId;
        return false;
    }

    public static bool TryParseDirection(string? value, out ProductSortDirection direction)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            direction = ProductSortDirection.Ascending;
            return true;
        }

        var text = value.Trim();
        if (string.Equals(text, "asc", StringComparison.OrdinalIgnoreCase))
        {
            direction = ProductSortDirection.Ascending;
            return true;
        }

        if (string.Equals(text, "desc", StringComparison.OrdinalIgnoreCase))
        {
            direction = ProductSortDirection.Descending;
            return true;
        }

        direction = ProductSortDirection.Ascending;
        return false;
    }
}
