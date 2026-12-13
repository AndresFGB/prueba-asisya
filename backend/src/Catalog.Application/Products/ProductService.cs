using Catalog.Application.Caching;
using Catalog.Application.Categories;
using Catalog.Application.Options;
using Catalog.Application.Suppliers;
using Catalog.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Catalog.Application.Products;

/// <summary>Creación, consulta, actualización y eliminación de productos (R04F, R07F, R11F–R13F).</summary>
public sealed class ProductService(
    IProductRepository products,
    ICategoryRepository categories,
    ISupplierRepository suppliers,
    ICatalogCache cache,
    IOptions<PaginationOptions> pagination)
{
    /// <summary>No guarda nada si la categoría o el proveedor no existen.</summary>
    public async Task<ProductWriteResult> CreateAsync(ProductRequest request, CancellationToken cancellationToken)
    {
        // CategoryId llega validado como obligatorio; la existencia se comprueba aquí (diseño D3).
        var category = await categories.FindByIdAsync(request.CategoryId!.Value, cancellationToken);
        if (category is null)
        {
            return new(ProductWriteStatus.CategoryNotFound);
        }

        var supplier = await FindSupplierAsync(request.SupplierId, cancellationToken);
        if (request.SupplierId is not null && supplier is null)
        {
            return new(ProductWriteStatus.SupplierNotFound);
        }

        var product = request.ToProduct();
        await products.AddAsync(product, cancellationToken);

        return new(ProductWriteStatus.Saved, product.ToResponse(category, supplier));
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
                query.SupplierId,
                query.MinPrice,
                query.MaxPrice,
                NormalizeSearch(query.Search),
                sortField,
                sortDirection),
            cancellationToken);

        return new PagedResponse<ProductResponse>
        {
            Items = [.. found.Items.Select(product => product.ToResponse(product.Category, product.Supplier))],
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
        var response = product?.ToResponse(product.Category, product.Supplier);
        if (response is not null)
        {
            cache.Set(key, response);
        }

        return response;
    }

    public async Task<ProductWriteResult> UpdateAsync(
        int productId,
        ProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await products.FindForUpdateAsync(productId, cancellationToken);
        if (product is null)
        {
            return new(ProductWriteStatus.ProductNotFound);
        }

        var category = await categories.FindByIdAsync(request.CategoryId!.Value, cancellationToken);
        if (category is null)
        {
            return new(ProductWriteStatus.CategoryNotFound);
        }

        var supplier = await FindSupplierAsync(request.SupplierId, cancellationToken);
        if (request.SupplierId is not null && supplier is null)
        {
            return new(ProductWriteStatus.SupplierNotFound);
        }

        request.ApplyTo(product);

        if (!await products.TrySaveAsync(product, cancellationToken))
        {
            return new(ProductWriteStatus.ProductNotFound);
        }

        cache.Remove(CatalogCacheKeys.Product(productId));

        return new(ProductWriteStatus.Saved, product.ToResponse(category, supplier));
    }

    public async Task<ProductDeleteStatus> DeleteAsync(int productId, CancellationToken cancellationToken)
    {
        var status = await products.DeleteAsync(productId, cancellationToken);
        if (status == ProductDeleteStatus.Deleted)
        {
            cache.Remove(CatalogCacheKeys.Product(productId));
        }

        return status;
    }

    private async Task<Supplier?> FindSupplierAsync(int? supplierId, CancellationToken cancellationToken) =>
        supplierId is { } id ? await suppliers.FindByIdAsync(id, cancellationToken) : null;

    private static string? NormalizeSearch(string? search) =>
        string.IsNullOrWhiteSpace(search) ? null : search.Trim();
}
