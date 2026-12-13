using Catalog.Application.Common;
using Catalog.Application.Options;
using Catalog.Application.Products;
using Microsoft.Extensions.Options;

namespace Catalog.Application.Customers;

/// <summary>Creación, consulta y actualización de clientes (R59F–R61F).</summary>
public sealed class CustomerService(ICustomerRepository customers, IOptions<PaginationOptions> pagination)
{
    public async Task<CustomerResponse> CreateAsync(CustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = request.ToCustomer();
        await customers.AddAsync(customer, cancellationToken);

        return customer.ToResponse();
    }

    /// <summary>Página del listado, o null si el tamaño supera el máximo configurado.</summary>
    public async Task<PagedResponse<CustomerResponse>?> ListAsync(
        NamedPageQuery query,
        CancellationToken cancellationToken)
    {
        if (query.PageSize > pagination.Value.MaxPageSize)
        {
            return null;
        }

        return await PageWindow.LoadAsync<CustomerResponse>(query, async (offset, search) =>
        {
            var (items, totalCount) = await customers.ListAsync(offset, query.PageSize, search, cancellationToken);
            return ([.. items.Select(customer => customer.ToResponse())], totalCount);
        });
    }

    /// <summary>Devuelve null si el cliente no existe.</summary>
    public async Task<CustomerResponse?> UpdateAsync(
        int customerId,
        CustomerRequest request,
        CancellationToken cancellationToken)
    {
        var customer = await customers.FindForUpdateAsync(customerId, cancellationToken);
        if (customer is null)
        {
            return null;
        }

        request.ApplyTo(customer);
        await customers.SaveAsync(cancellationToken);

        return customer.ToResponse();
    }
}
