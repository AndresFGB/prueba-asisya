using System.Text.Json;
using Catalog.Domain.Entities;

namespace Catalog.Application.Audit;

public static class AuditMappings
{
    public const string Success = "Éxito";

    private const string Unknown = "desconocido";

    public static AuditLog ToLog(this AuditDraft draft, IAuditContext context, DateTime nowUtc) =>
        new()
        {
            UserId = draft.UserId ?? context.UserId,
            UserName = Fit(draft.UserName ?? context.UserName, User.UserNameMaxLength),
            Action = draft.Action,
            EntityType = draft.EntityType,
            EntityId = Fit(draft.EntityId, AuditLog.EntityIdMaxLength),
            OccurredAt = nowUtc,
            IpAddress = Fit(OrUnknown(context.IpAddress), AuditLog.IpMaxLength),
            UserAgent = Fit(OrUnknown(context.UserAgent), AuditLog.UserAgentMaxLength),
            CorrelationId = Fit(context.CorrelationId, AuditLog.CorrelationMaxLength),
            Instance = Fit(context.Instance, AuditLog.InstanceMaxLength),
            // Una operación fallida no cambió nada: no hay valores nuevos que contar.
            OldValues = Json(draft.OldValues),
            NewValues = draft.Failure is null ? Json(draft.NewValues) : null,
            Reason = draft.Reason is null ? null : Fit(draft.Reason, AuditLog.ReasonMaxLength),
            Result = draft.Failure is null ? Success : Fit($"Fallo: {draft.Failure}", AuditLog.ResultMaxLength),
        };

    public static AuditResponse ToResponse(this AuditLog log) =>
        new()
        {
            AuditId = log.AuditId,
            UserId = log.UserId,
            UserName = log.UserName,
            Action = log.Action,
            EntityType = log.EntityType,
            EntityId = log.EntityId,
            OccurredAt = log.OccurredAt,
            IpAddress = log.IpAddress,
            UserAgent = log.UserAgent,
            CorrelationId = log.CorrelationId,
            Instance = log.Instance,
            OldValues = Parse(log.OldValues),
            NewValues = Parse(log.NewValues),
            Reason = log.Reason,
            Result = log.Result,
        };

    private static string OrUnknown(string value) => string.IsNullOrWhiteSpace(value) ? Unknown : value;

    /// <summary>Recorta a la columna: un encabezado enorme no puede tumbar la operación.</summary>
    private static string Fit(string value, int length) => value.Length <= length ? value : value[..length];

    private static string? Json(object? values) =>
        values is null ? null : JsonSerializer.Serialize(values, JsonSerializerOptions.Web);

    private static JsonElement? Parse(string? json) =>
        json is null ? null : JsonSerializer.Deserialize<JsonElement>(json);
}
