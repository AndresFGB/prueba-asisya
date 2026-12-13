using Catalog.Application.Common;
using Catalog.Application.Products;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Catalog.Infrastructure.Persistence;

public class ProductRepository(CatalogDbContext context) : IProductRepository
{
    public async Task<ProductListResult> ListAsync(
        ProductListFilter filter,
        CancellationToken cancellationToken)
    {
        var query = Matching(filter);
        var totalCount = await query.CountAsync(cancellationToken);

        var items = await Ordered(query, filter)
            .Skip(filter.Offset)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new ProductListResult(items, totalCount);
    }

    public IAsyncEnumerable<Product> StreamAsync(ProductListFilter filter, CancellationToken cancellationToken) =>
        Ordered(Matching(filter), filter).AsAsyncEnumerable();

    private IQueryable<Product> Matching(ProductListFilter filter)
    {
        var query = context.Products.AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.Supplier)
            .AsQueryable();

        if (filter.CategoryId is { } categoryId)
        {
            query = query.Where(product => product.CategoryId == categoryId);
        }

        if (filter.SupplierId is { } supplierId)
        {
            query = query.Where(product => product.SupplierId == supplierId);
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
            var pattern = LikePatterns.Contains(search);
            query = query.Where(product => EF.Functions.ILike(product.ProductName, pattern, LikePatterns.Escape));
        }

        return query;
    }

    private static IQueryable<Product> Ordered(IQueryable<Product> query, ProductListFilter filter)
    {
        return (filter.SortField, filter.SortDirection) switch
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
    }

    public Task<Product?> FindWithCategoryAsync(int productId, CancellationToken cancellationToken) =>
        context.Products.AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.Supplier)
            .SingleOrDefaultAsync(product => product.ProductId == productId, cancellationToken);

    public Task<Product?> FindForUpdateAsync(int productId, CancellationToken cancellationToken) =>
        context.Products.SingleOrDefaultAsync(product => product.ProductId == productId, cancellationToken);

    public async Task AddAsync(Product product, CancellationToken cancellationToken)
    {
        context.Products.Add(product);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<SaveStatus> TrySaveAsync(Product product, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return SaveStatus.Saved;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // Entre la lectura y el guardado, otro lo eliminó o lo cambió.
            var current = await exception.Entries[0].GetDatabaseValuesAsync(cancellationToken);
            context.Entry(product).State = EntityState.Detached;
            return current is null ? SaveStatus.NotFound : SaveStatus.Stale;
        }
    }

    public async Task<ProductDeleteStatus> DeleteAsync(int productId, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await context.Products
                .Where(product => product.ProductId == productId)
                .ExecuteDeleteAsync(cancellationToken);

            return deleted > 0 ? ProductDeleteStatus.Deleted : ProductDeleteStatus.NotFound;
        }
        // Con ON DELETE RESTRICT, PostgreSQL 18 responde 23001; antes, 23503.
        catch (PostgresException exception) when (exception.SqlState is
            PostgresErrorCodes.RestrictViolation or PostgresErrorCodes.ForeignKeyViolation)
        {
            // R72F: la única llave que apunta a Products es la del detalle de las órdenes.
            return ProductDeleteStatus.HasSales;
        }
    }
}
