using Catalog.Application.Products;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

public class ProductRepository(CatalogDbContext context) : IProductRepository
{
    public async Task<ProductListResult> ListAsync(
        ProductListFilter filter,
        CancellationToken cancellationToken)
    {
        var query = context.Products.AsNoTracking()
            .Include(product => product.Category)
            .AsQueryable();

        if (filter.CategoryId is { } categoryId)
        {
            query = query.Where(product => product.CategoryId == categoryId);
        }

        // Un producto sin precio no cumple un filtro de precio: NULL >= x no es verdadero (R09F).
        if (filter.MinPrice is { } minPrice)
        {
            query = query.Where(product => product.UnitPrice >= minPrice);
        }

        if (filter.MaxPrice is { } maxPrice)
        {
            query = query.Where(product => product.UnitPrice <= maxPrice);
        }

        if (filter.Search is { } search)
        {
            // El texto se escapa para que \ % y _ sean literales (R06NF, diseño D3).
            var pattern = $"%{EscapeLike(search)}%";
            query = query.Where(product => EF.Functions.ILike(product.ProductName, pattern, "\\"));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var ordered = (filter.SortField, filter.SortDirection) switch
        {
            (ProductSortField.Name, ProductSortDirection.Ascending) =>
                query.OrderBy(product => product.ProductName).ThenBy(product => product.ProductId),
            (ProductSortField.Name, ProductSortDirection.Descending) =>
                query.OrderByDescending(product => product.ProductName).ThenByDescending(product => product.ProductId),
            (ProductSortField.Price, ProductSortDirection.Ascending) =>
                query.OrderBy(product => product.UnitPrice).ThenBy(product => product.ProductId),
            (ProductSortField.Price, ProductSortDirection.Descending) =>
                query.OrderByDescending(product => product.UnitPrice).ThenByDescending(product => product.ProductId),
            _ => query.OrderBy(product => product.ProductId),
        };

        var items = await ordered
            .Skip(filter.Offset)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new ProductListResult(items, totalCount);
    }

    public Task<Product?> FindWithCategoryAsync(int productId, CancellationToken cancellationToken) =>
        context.Products.AsNoTracking()
            .Include(product => product.Category)
            .SingleOrDefaultAsync(product => product.ProductId == productId, cancellationToken);

    public Task<Product?> FindForUpdateAsync(int productId, CancellationToken cancellationToken) =>
        context.Products.SingleOrDefaultAsync(product => product.ProductId == productId, cancellationToken);

    public async Task AddAsync(Product product, CancellationToken cancellationToken)
    {
        context.Products.Add(product);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> TrySaveAsync(Product product, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Se eliminó entre la lectura y el guardado.
            context.Entry(product).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> DeleteAsync(int productId, CancellationToken cancellationToken) =>
        await context.Products
            .Where(product => product.ProductId == productId)
            .ExecuteDeleteAsync(cancellationToken) > 0;

    private static string EscapeLike(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
