using Catalog.Application.Products;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

public class ProductRepository(CatalogDbContext context) : IProductRepository
{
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
}
