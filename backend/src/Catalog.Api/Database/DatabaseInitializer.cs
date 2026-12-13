using Catalog.Application.Auth;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Api.Database;

/// <summary>
/// Lo que hace el servicio <c>migrate</c> de Docker Compose: aplica las migraciones y crea el
/// administrador si no existe, una sola vez y antes de que arranquen las réplicas (R15NF, AD-09).
/// </summary>
public static class DatabaseInitializer
{
    public const string Command = "migrate";

    public static async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Database.MigrateAsync(cancellationToken);
        await scope.ServiceProvider.GetRequiredService<AdminSeeder>().SeedAsync(cancellationToken);
    }
}
