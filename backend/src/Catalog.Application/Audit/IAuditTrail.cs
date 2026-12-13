namespace Catalog.Application.Audit;

public interface IAuditTrail
{
    /// <summary>
    /// Ejecuta <paramref name="operation"/> y guarda su evento en la misma transacción. Si la
    /// operación deja <see cref="AuditDraft.Failure"/> o lanza una excepción, se revierte y el
    /// evento de fallo se guarda aparte (R29NF).
    /// </summary>
    Task<T> RunAsync<T>(
        AuditDraft draft,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken);

    /// <summary>Evento sin operación que proteger, como el inicio de sesión (R23F).</summary>
    Task RecordAsync(AuditDraft draft, CancellationToken cancellationToken);
}
