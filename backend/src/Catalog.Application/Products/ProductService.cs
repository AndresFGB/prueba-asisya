using Catalog.Application.Caching;
using Catalog.Application.Categories;
using Catalog.Application.Options;
using Microsoft.Extensions.Options;

namespace Catalog.Application.Products;

/// <summary>Creación, consulta, actualización y eliminación de productos (R04F, R07F, R11F–R13F).</summary>
public sealed class ProductService(
    IProductRepository products,
    ICategoryRepository categories,
    ICatalogCache cache,
    IOptions<PaginationOptions> pagination)
{
    /// <summary>Devuelve el producto creado, o null si la categoría no existe.</summary>
    public async Task<ProductResponse?> CreateAsync(ProductRequest request, CancellationToken cancellationToken)
    {
        // CategoryId llega validado como obligatorio; la existencia se comprueba aquí (diseño D3).
        var category = await categories.FindByIdAsync(request.CategoryId!.Value, cancellationToken);
        if (category is null)
        {
            return null;
        }

        var product = request.ToProduct();
        await products.AddAsync(product, cancellationToken);

        return product.ToResponse(category);
    }

    /// <summary>
    /// Página del listado, o null si el tamaño supera el máximo configurado (diseño D2). El
    /// desplazamiento se calcula en <see cref="long"/>: si no cabe en el de la consulta, la
    /// página es vacía sin ir a la base de datos (diseño D4).
    /// </summary>
    public async Task<PagedResponse<ProductResponse>?> ListAsync(
        ProductListQuery query,
        CancellationToken cancellationToken)
    {
        if (query.PageSize > pagination.Value.MaxPageSize)
        {
            return null;
        }

        var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset > int.MaxValue)
        {
            return new PagedResponse<ProductResponse>
            {
                Page = query.Page,
                PageSize = query.PageSize,
            };
        }

        _ = ProductSorting.TryParseField(query.SortBy, out var sortField);
        _ = ProductSorting.TryParseDirection(query.SortDirection, out var sortDirection);

        var found = await products.ListAsync(
            new ProductListFilter(
                (int)offset,
                query.PageSize,
                query.CategoryId,
                query.MinPrice,
                query.MaxPrice,
                NormalizeSearch(query.Search),
                sortField,
                sortDirection),
            cancellationToken);

        return new PagedResponse<ProductResponse>
        {
            Items = [.. found.Items.Select(product => product.ToResponse(product.Category))],
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = found.TotalCount,
            TotalPages = (int)(((long)found.TotalCount + query.PageSize - 1) / query.PageSize),
        };
    }

    /// <summary>Detalle desde la caché o, si falta, desde la base (R36NF, diseño D5). Un 404 no se guarda.</summary>
    public async Task<ProductResponse?> GetAsync(int productId, CancellationToken cancellationToken)
    {
        var key = CatalogCacheKeys.Product(productId);
        if (cache.TryGet<ProductResponse>(key, out var cached))
        {
            return cached;
        }

        var product = await products.FindWithCategoryAsync(productId, cancellationToken);
        var response = product?.ToResponse(product.Category);
        if (response is not null)
        {
            cache.Set(key, response);
        }

        return response;
    }

    public async Task<ProductUpdateResult> UpdateAsync(
        int productId,
        ProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await products.FindForUpdateAsync(productId, cancellationToken);
        if (product is null)
        {
            return new(ProductUpdateStatus.ProductNotFound);
        }

        var category = await categories.FindByIdAsync(request.CategoryId!.Value, cancellationToken);
        if (category is null)
        {
            return new(ProductUpdateStatus.CategoryNotFound);
        }

        request.ApplyTo(product);

        if (!await products.TrySaveAsync(product, cancellationToken))
        {
            return new(ProductUpdateStatus.ProductNotFound);
        }

        cache.Remove(CatalogCacheKeys.Product(productId));

        return new(ProductUpdateStatus.Updated, product.ToResponse(category));
    }

    public async Task<bool> DeleteAsync(int productId, CancellationToken cancellationToken)
    {
        if (!await products.DeleteAsync(productId, cancellationToken))
        {
            return false;
        }

        cache.Remove(CatalogCacheKeys.Product(productId));
        return true;
    }

    private static string? NormalizeSearch(string? search) =>
        string.IsNullOrWhiteSpace(search) ? null : search.Trim();
}
