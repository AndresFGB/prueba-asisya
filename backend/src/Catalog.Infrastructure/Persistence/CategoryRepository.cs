using Catalog.Application.Categories;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Catalog.Infrastructure.Persistence;

public class CategoryRepository(CatalogDbContext context) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken) =>
        await context.Categories.AsNoTracking()
            .OrderBy(category => category.CategoryName)
            .ToListAsync(cancellationToken);

    public Task<Category?> FindByIdAsync(int categoryId, CancellationToken cancellationToken) =>
        context.Categories.AsNoTracking()
            .SingleOrDefaultAsync(category => category.CategoryId == categoryId, cancellationToken);

    public Task<Category?> FindByNameAsync(string categoryName, CancellationToken cancellationToken) =>
        context.Categories.AsNoTracking()
            .SingleOrDefaultAsync(category => category.CategoryName == categoryName, cancellationToken);

    public async Task<bool> TryAddAsync(Category category, CancellationToken cancellationToken)
    {
        context.Categories.Add(category);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            context.Entry(category).State = EntityState.Detached;
            return false;
        }
    }
}
