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

        var context = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await context.Database.MigrateAsync(cancellationToken);

        // R28NF: las réplicas se conectan con este usuario, no con el dueño.
        var configuration = scope.ServiceProvider.GetService<IConfiguration>();
        if (configuration?["Database:AppUser"] is { Length: > 0 } appUser)
        {
            await AppDatabaseRole.EnsureAsync(
                context,
                appUser,
                configuration["Database:AppPassword"] ?? string.Empty,
                cancellationToken);
        }

        await scope.ServiceProvider.GetRequiredService<AdminSeeder>().SeedAsync(cancellationToken);

        // Solo donde se pide (Docker Compose): las pruebas parten de tablas vacías.
        if (configuration?.GetValue<bool>("Database:SeedSampleData") is true)
        {
            await SampleData.SeedAsync(context, cancellationToken);
        }
    }
}
