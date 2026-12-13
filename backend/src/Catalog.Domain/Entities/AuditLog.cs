namespace Catalog.Domain.Entities;

/// <summary>Constancia de una operación (ED-04, R07I). Solo se inserta (R28NF).</summary>
public class AuditLog
{
    public const int ActionMaxLength = 20;
    public const int EntityMaxLength = 20;
    public const int EntityIdMaxLength = 50;
    public const int IpMaxLength = 45;
    public const int UserAgentMaxLength = 300;
    public const int CorrelationMaxLength = 100;
    public const int InstanceMaxLength = 100;
    public const int ReasonMaxLength = 200;
    public const int ResultMaxLength = 200;

    public long AuditId { get; set; }

    /// <summary>Vacío en un inicio de sesión fallido.</summary>
    public int? UserId { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string EntityType { get; set; } = string.Empty;

    public string EntityId { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; }

    public string IpAddress { get; set; } = string.Empty;

    public string UserAgent { get; set; } = string.Empty;

    public string CorrelationId { get; set; } = string.Empty;

    public string Instance { get; set; } = string.Empty;

    /// <summary>JSON.</summary>
    public string? OldValues { get; set; }

    /// <summary>JSON.</summary>
    public string? NewValues { get; set; }

    public string? Reason { get; set; }

    public string Result { get; set; } = string.Empty;
}
