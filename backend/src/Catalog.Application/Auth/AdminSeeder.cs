using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Catalog.Application.Auth;

/// <summary>Crea el administrador si no existe ningún usuario (R06I, R09NF).</summary>
public sealed class AdminSeeder(IUserRepository users, IPasswordHasher hasher, IOptions<AdminOptions> options)
{
    /// <summary>Devuelve true si creó el administrador.</summary>
    public async Task<bool> SeedAsync(CancellationToken cancellationToken)
    {
        if (await users.AnyAsync(cancellationToken))
        {
            return false;
        }

        var admin = new User
        {
            UserName = options.Value.UserName,
            PasswordHash = hasher.Hash(options.Value.Password),
        };

        return await users.TryAddAsync(admin, cancellationToken);
    }
}
