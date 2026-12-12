using Catalog.Application.Health;

namespace Catalog.Infrastructure.Persistence;

public class DatabaseStatus(CatalogDbContext context) : IDatabaseStatus
{
    public Task<bool> IsReachableAsync(CancellationToken cancellationToken) =>
        context.Database.CanConnectAsync(cancellationToken);
}
