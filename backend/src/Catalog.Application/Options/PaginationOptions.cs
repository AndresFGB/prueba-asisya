namespace Catalog.Application.Options;

/// <summary>Paginación del listado de productos (R35NF, S-09). Sección <c>Pagination</c>.</summary>
public class PaginationOptions
{
    public const string SectionName = "Pagination";

    public int DefaultPageSize { get; set; } = 20;

    public int MaxPageSize { get; set; } = 100;
}
