using Catalog.Application.BulkLoads;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;

namespace Catalog.Infrastructure.Persistence;

/// <summary>La tabla BulkLoads como cola, con FOR UPDATE SKIP LOCKED (R26NF, R24NF).</summary>
public class BulkLoadQueue(CatalogDbContext context) : IBulkLoadQueue
{
    private const string ClaimSql = """
        WITH next AS (
            SELECT "BulkLoadId", "Status" = 'EnProceso' AND "ProcessedBy" IS NOT NULL AS resumed
            FROM "BulkLoads"
            WHERE "Status" = 'Pendiente'
               OR ("Status" = 'EnProceso' AND ("LeaseUntil" IS NULL OR "LeaseUntil" < @now))
            ORDER BY "BulkLoadId"
            LIMIT 1
            FOR UPDATE SKIP LOCKED)
        UPDATE "BulkLoads" AS load
        SET "Status" = 'EnProceso', "ProcessedBy" = @replica, "LeaseUntil" = @lease,
            "StartedAt" = COALESCE(load."StartedAt", @now),
            "ResumeCount" = load."ResumeCount" + CASE WHEN next.resumed THEN 1 ELSE 0 END
        FROM next
        WHERE load."BulkLoadId" = next."BulkLoadId"
        RETURNING load."BulkLoadId", next.resumed
        """;

    public async Task<BulkLoad?> TryClaimNextAsync(
        string replicaName,
        DateTime nowUtc,
        TimeSpan lease,
        CancellationToken ct)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        int bulkLoadId;
        bool resumed;
        var connection = (NpgsqlConnection)context.Database.GetDbConnection();
        await using (var command = new NpgsqlCommand(
            ClaimSql,
            connection,
            (NpgsqlTransaction)transaction.GetDbTransaction()))
        {
            command.Parameters.AddWithValue("replica", NpgsqlDbType.Varchar, replicaName);
            command.Parameters.AddWithValue("now", NpgsqlDbType.TimestampTz, nowUtc);
            command.Parameters.AddWithValue("lease", NpgsqlDbType.TimestampTz, nowUtc + lease);

            await using var reader = await command.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
            {
                return null;
            }

            bulkLoadId = reader.GetInt32(0);
            resumed = reader.GetBoolean(1);
        }

        var load = await context.BulkLoads.AsNoTracking()
            .SingleAsync(candidate => candidate.BulkLoadId == bulkLoadId, ct);
        if (resumed)
        {
            context.AuditLogs.Add(BulkLoadResume.ToAuditLog(load, replicaName, nowUtc));
            await context.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);

        return load;
    }
}
