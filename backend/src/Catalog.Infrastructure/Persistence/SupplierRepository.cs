using Catalog.Application.Suppliers;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

public class SupplierRepository(CatalogDbContext context) : ISupplierRepository
{
    public async Task<(IReadOnlyList<Supplier> Items, int TotalCount)> ListAsync(
        int offset,
        int pageSize,
        string? search,
        CancellationToken cancellationToken)
    {
        var query = context.Suppliers.AsNoTracking();

        if (search is not null)
        {
            var pattern = LikePatterns.Contains(search);
            query = query.Where(supplier => EF.Functions.ILike(supplier.CompanyName, pattern, LikePatterns.Escape));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(supplier => supplier.CompanyName)
            .ThenBy(supplier => supplier.SupplierId)
            .Skip(offset)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Supplier?> FindByIdAsync(int supplierId, CancellationToken cancellationToken) =>
        context.Suppliers.AsNoTracking()
            .SingleOrDefaultAsync(supplier => supplier.SupplierId == supplierId, cancellationToken);

    public Task<Supplier?> FindForUpdateAsync(int supplierId, CancellationToken cancellationToken) =>
        context.Suppliers.SingleOrDefaultAsync(supplier => supplier.SupplierId == supplierId, cancellationToken);

    public async Task AddAsync(Supplier supplier, CancellationToken cancellationToken)
    {
        context.Suppliers.Add(supplier);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
