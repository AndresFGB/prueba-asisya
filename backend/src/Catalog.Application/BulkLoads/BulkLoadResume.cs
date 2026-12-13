using System.Globalization;
using System.Text.Json;
using Catalog.Application.Audit;
using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>Constancia de que una carga interrumpida se retomó (R46NF).</summary>
public static class BulkLoadResume
{
    private const string Actor = "sistema";

    private static readonly NumberFormatInfo Thousands = new() { NumberGroupSeparator = "." };

    public static AuditLog ToAuditLog(BulkLoad load, string replica, DateTime nowUtc)
    {
        var batch = load.PendingBatches().Cast<int?>().FirstOrDefault();
        var detail = batch is { } number
            ? $"lote {number}, filas {Format(load.FirstRowOf(number))} a "
                + Format(load.FirstRowOf(number) + load.SizeOf(number) - 1)
            : "sin lotes pendientes";

        return new AuditLog
        {
            UserName = Actor,
            Action = AuditActions.Resume,
            EntityType = AuditEntities.BulkLoad,
            EntityId = load.BulkLoadId.ToString(CultureInfo.InvariantCulture),
            OccurredAt = nowUtc,
            IpAddress = Actor,
            UserAgent = Actor,
            CorrelationId = string.Empty,
            Instance = replica,
            NewValues = JsonSerializer.Serialize(
                new { batch, detail, load.ResumeCount },
                JsonSerializerOptions.Web),
            Result = AuditMappings.Success,
        };
    }

    private static string Format(int value) => value.ToString("#,0", Thousands);
}
