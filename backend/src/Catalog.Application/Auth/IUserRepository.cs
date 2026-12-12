using Catalog.Domain.Entities;

namespace Catalog.Application.Auth;

public interface IUserRepository
{
    Task<User?> FindByUserNameAsync(string userName, CancellationToken cancellationToken);

    Task<bool> AnyAsync(CancellationToken cancellationToken);

    /// <summary>Guarda el usuario; devuelve false si el nombre ya existe.</summary>
    Task<bool> TryAddAsync(User user, CancellationToken cancellationToken);
}
