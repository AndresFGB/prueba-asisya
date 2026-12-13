using Catalog.Application.Products;

namespace Catalog.Application.Common;

/// <summary>Traduce una <see cref="NamedPageQuery"/> a desplazamiento y respuesta paginada.</summary>
public static class PageWindow
{
    /// <summary>
    /// Página pedida a partir de <paramref name="load"/>. El desplazamiento se calcula en
    /// <see cref="long"/>: si no cabe, la página es vacía sin ir a la base de datos.
    /// </summary>
    public static async Task<PagedResponse<T>> LoadAsync<T>(
        NamedPageQuery query,
        Func<int, string?, Task<(IReadOnlyList<T> Items, int TotalCount)>> load)
    {
        var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset > int.MaxValue)
        {
            return new PagedResponse<T> { Page = query.Page, PageSize = query.PageSize };
        }

        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        var (items, totalCount) = await load((int)offset, search);

        return new PagedResponse<T>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)(((long)totalCount + query.PageSize - 1) / query.PageSize),
        };
    }
}
