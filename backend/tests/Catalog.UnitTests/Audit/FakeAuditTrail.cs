using Catalog.Application.Audit;

namespace Catalog.UnitTests.Audit;

/// <summary>Ejecuta la operación sin transacción y guarda lo que se habría auditado.</summary>
public sealed class FakeAuditTrail : IAuditTrail
{
    public List<AuditDraft> Drafts { get; } = [];

    public async Task<T> RunAsync<T>(
        AuditDraft draft,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        Drafts.Add(draft);
        return await operation(cancellationToken);
    }

    public Task RecordAsync(AuditDraft draft, CancellationToken cancellationToken)
    {
        Drafts.Add(draft);
        return Task.CompletedTask;
    }
}
