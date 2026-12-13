using Catalog.Application.Audit;
using Microsoft.Extensions.Logging;

namespace Catalog.Infrastructure.Persistence;

/// <summary>
/// Operación y evento en una transacción sobre el contexto de la petición, que es el mismo que
/// usan los repositorios (R29NF, diseño D1).
/// </summary>
public class AuditTrail(
    CatalogDbContext context,
    IAuditContext request,
    TimeProvider clock,
    ILogger<AuditTrail> logger) : IAuditTrail
{
    public async Task<T> RunAsync<T>(
        AuditDraft draft,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        T result;
        try
        {
            result = await InTransactionAsync(draft, operation, cancellationToken);
        }
        catch (Exception exception)
        {
            // Solo el tipo: el mensaje puede traer datos de la conexión (R30NF).
            draft.Failure = exception.GetType().Name;
            await TryRecordFailureAsync(draft);
            throw;
        }

        if (draft.Failure is not null)
        {
            await RecordAsync(draft, CancellationToken.None);
        }

        return result;
    }

    public async Task RecordAsync(AuditDraft draft, CancellationToken cancellationToken)
    {
        // Lo que la operación revertida dejó pendiente no se puede guardar con el evento.
        context.ChangeTracker.Clear();
        context.AuditLogs.Add(draft.ToLog(request, clock.GetUtcNow().UtcDateTime));
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Al salir sin confirmar, todo se revierte.</summary>
    private async Task<T> InTransactionAsync<T>(
        AuditDraft draft,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await operation(cancellationToken);

        if (draft.Failure is null)
        {
            context.AuditLogs.Add(draft.ToLog(request, clock.GetUtcNow().UtcDateTime));
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }

    /// <summary>Si tampoco se puede escribir el evento, prevalece el error original.</summary>
    private async Task TryRecordFailureAsync(AuditDraft draft)
    {
        try
        {
            await RecordAsync(draft, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "No se pudo registrar el fallo de {Action} sobre {EntityType}.",
                draft.Action,
                draft.EntityType);
        }
    }
}
