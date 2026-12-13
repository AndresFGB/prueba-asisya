namespace Catalog.Application.Products;

/// <summary>Página del listado (R07F): elementos, página aplicada, tamaño, total y total de páginas.</summary>
public sealed class PagedResponse<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }

    public int TotalPages { get; init; }
}
