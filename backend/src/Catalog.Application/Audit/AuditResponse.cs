using System.Text.Json;

namespace Catalog.Application.Audit;

/// <summary>Un evento de <c>GET /audit</c> (R27F).</summary>
public sealed class AuditResponse
{
    public long AuditId { get; init; }

    public int? UserId { get; init; }

    public string UserName { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public string EntityType { get; init; } = string.Empty;

    public string EntityId { get; init; } = string.Empty;

    public DateTime OccurredAt { get; init; }

    public string IpAddress { get; init; } = string.Empty;

    public string UserAgent { get; init; } = string.Empty;

    public string CorrelationId { get; init; } = string.Empty;

    public string Instance { get; init; } = string.Empty;

    public JsonElement? OldValues { get; init; }

    public JsonElement? NewValues { get; init; }

    public string? Reason { get; init; }

    public string Result { get; init; } = string.Empty;
}
