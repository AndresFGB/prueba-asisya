using Catalog.Application.Auth;

namespace Catalog.Api.Authentication;

/// <summary>
/// Siembra el administrador antes de aceptar peticiones (R06I, diseño D5). Requiere la base
/// disponible y migrada. En Docker Compose ya lo creó el servicio <c>migrate</c>; aquí cubre el desarrollo.
/// </summary>
public partial class AdminSeedingService(IServiceScopeFactory scopes, ILogger<AdminSeedingService> logger)
    : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<AdminSeeder>();

        if (await seeder.SeedAsync(cancellationToken))
        {
            LogAdminCreated(logger);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "Se creó el usuario administrador.")]
    private static partial void LogAdminCreated(ILogger logger);
}
