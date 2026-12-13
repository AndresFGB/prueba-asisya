using Catalog.Domain.Entities;

namespace Catalog.Application.Products;

/// <summary>
/// Criterio del listado que Application entrega al repositorio (diseño D3, D4). Lleva el
/// desplazamiento ya calculado en el servicio; la página la compone <see cref="ProductService"/>.
/// </summary>
public sealed record ProductListFilter(
    int Offset,
    int PageSize,
    int? CategoryId,
    int? SupplierId,
    decimal? MinPrice,
    decimal? MaxPrice,
    string? Search,
    ProductSortField SortField,
    ProductSortDirection SortDirection);

/// <summary>Filas de la página y total con los mismos filtros (R07F).</summary>
public sealed record ProductListResult(IReadOnlyList<Product> Items, int TotalCount);
