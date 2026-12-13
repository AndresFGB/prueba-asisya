using Catalog.Application.BulkLoads;
using Catalog.Application.Options;
using Microsoft.Extensions.Options;

namespace Catalog.Api.BulkLoads;

/// <summary>
/// Proceso de fondo de cada réplica: toma una carga Pendiente y la procesa; si no hay,
/// espera el intervalo configurado (R05F, R26NF, S-18, diseño D8).
/// </summary>
public sealed class BulkLoadWorker(
    IServiceScopeFactory scopes,
    IOptions<BulkLoadOptions> options,
    TimeProvider clock,
    ILogger<BulkLoadWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var queue = scope.ServiceProvider.GetRequiredService<IBulkLoadQueue>();
                var processor = scope.ServiceProvider.GetRequiredService<BulkLoadProcessor>();

                var replicaName = string.IsNullOrEmpty(options.Value.ReplicaName)
                    ? Environment.MachineName
                    : options.Value.ReplicaName;

                var load = await queue.TryClaimNextAsync(
                    replicaName,
                    clock.GetUtcNow().UtcDateTime,
                    stoppingToken);

                if (load is not null)
                {
                    await processor.ProcessAsync(load, stoppingToken);
                    continue;
                }

                await Task.Delay(PollInterval(), clock, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Error al procesar la cola de cargas masivas.");
                await Task.Delay(PollInterval(), clock, stoppingToken);
            }
        }
    }

    private TimeSpan PollInterval() =>
        TimeSpan.FromMilliseconds(options.Value.PollIntervalMilliseconds);
}
