using Catalog.Application.Customers;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

public class CustomerRepository(CatalogDbContext context) : ICustomerRepository
{
    public Task<Customer?> FindByIdAsync(int customerId, CancellationToken cancellationToken) =>
        context.Customers.AsNoTracking()
            .SingleOrDefaultAsync(customer => customer.CustomerId == customerId, cancellationToken);

    public async Task<(IReadOnlyList<Customer> Items, int TotalCount)> ListAsync(
        int offset,
        int pageSize,
        string? search,
        CancellationToken cancellationToken)
    {
        var query = context.Customers.AsNoTracking();

        if (search is not null)
        {
            var pattern = LikePatterns.Contains(search);
            query = query.Where(customer => EF.Functions.ILike(customer.CompanyName, pattern, LikePatterns.Escape));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(customer => customer.CompanyName)
            .ThenBy(customer => customer.CustomerId)
            .Skip(offset)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Customer?> FindForUpdateAsync(int customerId, CancellationToken cancellationToken) =>
        context.Customers.SingleOrDefaultAsync(customer => customer.CustomerId == customerId, cancellationToken);

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken)
    {
        context.Customers.Add(customer);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
