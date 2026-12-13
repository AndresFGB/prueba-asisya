using Catalog.Application.Common;
using Catalog.Application.Options;
using Catalog.Application.Products;
using Microsoft.Extensions.Options;

namespace Catalog.Application.Suppliers;

/// <summary>Creación, consulta y actualización de proveedores (R54F–R56F).</summary>
public sealed class SupplierService(ISupplierRepository suppliers, IOptions<PaginationOptions> pagination)
{
    public async Task<SupplierResponse> CreateAsync(SupplierRequest request, CancellationToken cancellationToken)
    {
        var supplier = request.ToSupplier();
        await suppliers.AddAsync(supplier, cancellationToken);

        return supplier.ToResponse();
    }

    /// <summary>Página del listado, o null si el tamaño supera el máximo configurado.</summary>
    public async Task<PagedResponse<SupplierResponse>?> ListAsync(
        NamedPageQuery query,
        CancellationToken cancellationToken)
    {
        if (query.PageSize > pagination.Value.MaxPageSize)
        {
            return null;
        }

        return await PageWindow.LoadAsync<SupplierResponse>(query, async (offset, search) =>
        {
            var (items, totalCount) = await suppliers.ListAsync(offset, query.PageSize, search, cancellationToken);
            return ([.. items.Select(supplier => supplier.ToResponse())], totalCount);
        });
    }

    /// <summary>Devuelve null si el proveedor no existe.</summary>
    public async Task<SupplierResponse?> UpdateAsync(
        int supplierId,
        SupplierRequest request,
        CancellationToken cancellationToken)
    {
        var supplier = await suppliers.FindForUpdateAsync(supplierId, cancellationToken);
        if (supplier is null)
        {
            return null;
        }

        request.ApplyTo(supplier);
        await suppliers.SaveAsync(cancellationToken);

        return supplier.ToResponse();
    }
}
