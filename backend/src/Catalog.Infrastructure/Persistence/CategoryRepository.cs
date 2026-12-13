using Catalog.Application.Categories;
using Catalog.Application.Common;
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

    public Task<Category?> FindForUpdateAsync(int categoryId, CancellationToken cancellationToken) =>
        context.Categories.SingleOrDefaultAsync(category => category.CategoryId == categoryId, cancellationToken);

    public async Task<SaveStatus> TrySaveAsync(Category category, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return SaveStatus.Saved;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            var current = await exception.Entries[0].GetDatabaseValuesAsync(cancellationToken);
            context.Entry(category).State = EntityState.Detached;
            return current is null ? SaveStatus.NotFound : SaveStatus.Stale;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            context.Entry(category).State = EntityState.Detached;
            return SaveStatus.DuplicateName;
        }
    }

    public async Task<CategoryDeleteStatus> DeleteAsync(int categoryId, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await context.Categories
                .Where(category => category.CategoryId == categoryId)
                .ExecuteDeleteAsync(cancellationToken);

            return deleted > 0 ? CategoryDeleteStatus.Deleted : CategoryDeleteStatus.NotFound;
        }
        // Con ON DELETE RESTRICT, PostgreSQL 18 responde 23001; antes, 23503.
        catch (PostgresException exception) when (exception.SqlState is
            PostgresErrorCodes.RestrictViolation or PostgresErrorCodes.ForeignKeyViolation)
        {
            return CategoryDeleteStatus.HasProducts;
        }
    }
}
