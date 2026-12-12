namespace Catalog.Application.Health;

public interface IDatabaseStatus
{
    Task<bool> IsReachableAsync(CancellationToken cancellationToken);
}
