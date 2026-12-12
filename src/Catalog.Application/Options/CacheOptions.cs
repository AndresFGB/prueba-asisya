namespace Catalog.Application.Options;

/// <summary>Caché de categorías y detalle de producto (R35NF, S-09, AD-08). Sección <c>Cache</c>.</summary>
public class CacheOptions
{
    public const string SectionName = "Cache";

    public int DurationSeconds { get; set; } = 30;
}
