using System.Globalization;
using Catalog.Application.Audit;
using Catalog.Application.Caching;
using Catalog.Application.Categories;
using Catalog.Application.Common;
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
    IOptions<PaginationOptions> pagination,
    IAuditTrail audit,
    IAuditContext context,
    TimeProvider clock)
{
    private const string ProductMissing = "El producto no existe.";
    private const string CategoryMissing = "La categoría no existe.";
    private const string SupplierMissing = "El proveedor no existe.";
    private const string StaleProduct = "El producto cambió desde que se leyó.";

    /// <summary>No guarda nada si la categoría o el proveedor no existen.</summary>
    public async Task<ProductWriteResult> CreateAsync(ProductRequest request, CancellationToken cancellationToken)
    {
        var draft = new AuditDraft(AuditActions.Create, AuditEntities.Product);

        return await audit.RunAsync(
            draft,
            async ct =>
            {
                // CategoryId llega validado como obligatorio; la existencia se comprueba aquí (diseño D3).
                var category = await categories.FindByIdAsync(request.CategoryId!.Value, ct);
                if (category is null)
                {
                    draft.Failure = CategoryMissing;
                    return new ProductWriteResult(ProductWriteStatus.CategoryNotFound);
                }

                var supplier = await FindSupplierAsync(request.SupplierId, ct);
                if (request.SupplierId is not null && supplier is null)
                {
                    draft.Failure = SupplierMissing;
                    return new(ProductWriteStatus.SupplierNotFound);
                }

                var product = request.ToProduct();
                product.CreatedBy = context.UserId;
                product.CreatedAt = clock.GetUtcNow().UtcDateTime;
                await products.AddAsync(product, ct);

                draft.EntityId = Id(product.ProductId);
                draft.NewValues = ProductSnapshot.Of(product);

                return new(ProductWriteStatus.Saved, product.ToResponse(category, supplier));
            },
            cancellationToken);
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

    /// <summary>
    /// Detalle desde la caché o, si falta, desde la base (R36NF, diseño D5). Con <paramref name="fresh"/>
    /// se lee de la base (R51F). Un 404 no se guarda.
    /// </summary>
    public async Task<ProductResponse?> GetAsync(int productId, bool fresh, CancellationToken cancellationToken)
    {
        var key = CatalogCacheKeys.Product(productId);
        if (!fresh && cache.TryGet<ProductResponse>(key, out var cached))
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
        UpdateProductRequest request,
        string? reason,
        CancellationToken cancellationToken)
    {
        var draft = new AuditDraft(AuditActions.Update, AuditEntities.Product)
        {
            EntityId = Id(productId),
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
        };

        var result = await audit.RunAsync(
            draft,
            async ct =>
            {
                var product = await products.FindForUpdateAsync(productId, ct);
                if (product is null)
                {
                    draft.Failure = ProductMissing;
                    return new ProductWriteResult(ProductWriteStatus.ProductNotFound);
                }

                draft.OldValues = ProductSnapshot.Of(product);

                if (product.Version != request.Version)
                {
                    draft.Failure = StaleProduct;
                    return new(ProductWriteStatus.StaleVersion);
                }

                var category = await categories.FindByIdAsync(request.CategoryId!.Value, ct);
                if (category is null)
                {
                    draft.Failure = CategoryMissing;
                    return new(ProductWriteStatus.CategoryNotFound);
                }

                var supplier = await FindSupplierAsync(request.SupplierId, ct);
                if (request.SupplierId is not null && supplier is null)
                {
                    draft.Failure = SupplierMissing;
                    return new(ProductWriteStatus.SupplierNotFound);
                }

                request.ApplyTo(product);
                product.UpdatedBy = context.UserId;
                product.UpdatedAt = clock.GetUtcNow().UtcDateTime;

                switch (await products.TrySaveAsync(product, ct))
                {
                    case SaveStatus.NotFound:
                        draft.Failure = ProductMissing;
                        return new(ProductWriteStatus.ProductNotFound);
                    case SaveStatus.Stale:
                        draft.Failure = StaleProduct;
                        return new(ProductWriteStatus.StaleVersion);
                }

                draft.NewValues = ProductSnapshot.Of(product);

                return new(ProductWriteStatus.Saved, product.ToResponse(category, supplier));
            },
            cancellationToken);

        // Después de confirmar: antes, otra petición volvería a guardar en caché el dato viejo.
        if (result.Status == ProductWriteStatus.Saved)
        {
            cache.Remove(CatalogCacheKeys.Product(productId));
        }

        return result;
    }

    public async Task<ProductDeleteStatus> DeleteAsync(
        int productId,
        string reason,
        CancellationToken cancellationToken)
    {
        var draft = new AuditDraft(AuditActions.Delete, AuditEntities.Product)
        {
            EntityId = Id(productId),
            Reason = reason.Trim(),
        };

        var status = await audit.RunAsync(
            draft,
            async ct =>
            {
                var existing = await products.FindWithCategoryAsync(productId, ct);
                draft.OldValues = existing is null ? null : ProductSnapshot.Of(existing);

                var deleted = await products.DeleteAsync(productId, ct);
                draft.Failure = deleted switch
                {
                    ProductDeleteStatus.NotFound => ProductMissing,
                    ProductDeleteStatus.HasSales => "El producto tiene ventas.",
                    _ => null,
                };

                return deleted;
            },
            cancellationToken);

        if (status == ProductDeleteStatus.Deleted)
        {
            cache.Remove(CatalogCacheKeys.Product(productId));
        }

        return status;
    }

    private static string Id(int productId) => productId.ToString(CultureInfo.InvariantCulture);

    private async Task<Supplier?> FindSupplierAsync(int? supplierId, CancellationToken cancellationToken) =>
        supplierId is { } id ? await suppliers.FindByIdAsync(id, cancellationToken) : null;

    private static string? NormalizeSearch(string? search) =>
        string.IsNullOrWhiteSpace(search) ? null : search.Trim();
}
