using Catalog.Domain.Entities;

namespace Catalog.Application.Audit;

/// <summary>Desde incluido y hasta excluido; sin valor, sin filtro.</summary>
public sealed record AuditFilter(
    int Offset,
    int PageSize,
    string? Action,
    string? EntityType,
    DateTime? FromUtc,
    DateTime? BeforeUtc);

public interface IAuditRepository
{
    /// <summary>Del más reciente al más antiguo.</summary>
    Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> ListAsync(
        AuditFilter filter,
        CancellationToken cancellationToken);
}
