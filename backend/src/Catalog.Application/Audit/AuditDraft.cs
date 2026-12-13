namespace Catalog.Application.Audit;

/// <summary>Lo que la operación sabe de sí misma; el resto lo pone <see cref="IAuditContext"/>.</summary>
public sealed class AuditDraft(string action, string entityType)
{
    public string Action { get; } = action;

    public string EntityType { get; } = entityType;

    public string EntityId { get; set; } = string.Empty;

    public object? OldValues { get; set; }

    public object? NewValues { get; set; }

    public string? Reason { get; set; }

    /// <summary>Con valor, la operación falló: se revierte y queda un evento de fallo (R29NF).</summary>
    public string? Failure { get; set; }

    /// <summary>Solo en el inicio de sesión, que todavía no tiene token.</summary>
    public int? UserId { get; set; }

    public string? UserName { get; set; }
}
