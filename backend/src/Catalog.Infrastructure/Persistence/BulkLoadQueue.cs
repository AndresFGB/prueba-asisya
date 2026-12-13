using Catalog.Application.BulkLoads;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace Catalog.Infrastructure.Persistence;

/// <summary>La tabla BulkLoads como cola, con FOR UPDATE SKIP LOCKED (R26NF, diseño D4).</summary>
public class BulkLoadQueue(CatalogDbContext context) : IBulkLoadQueue
{
    private const string ClaimSql = """
        UPDATE "BulkLoads"
        SET "Status" = 'EnProceso', "ProcessedBy" = @replica, "StartedAt" = @now
        WHERE "BulkLoadId" = (
            SELECT "BulkLoadId"
            FROM "BulkLoads"
            WHERE "Status" = 'Pendiente'
            ORDER BY "BulkLoadId"
            LIMIT 1
            FOR UPDATE SKIP LOCKED)
        RETURNING "BulkLoadId"
        """;

    public async Task<BulkLoad?> TryClaimNextAsync(
        string replicaName,
        DateTime nowUtc,
        CancellationToken ct)
    {
        await context.Database.OpenConnectionAsync(ct);

        var connection = (NpgsqlConnection)context.Database.GetDbConnection();
        await using var command = new NpgsqlCommand(ClaimSql, connection);
        command.Parameters.AddWithValue("replica", NpgsqlDbType.Varchar, replicaName);
        command.Parameters.AddWithValue("now", NpgsqlDbType.TimestampTz, nowUtc);

        var claimed = await command.ExecuteScalarAsync(ct);
        if (claimed is null)
        {
            return null;
        }

        var bulkLoadId = (int)claimed;
        return await context.BulkLoads.AsNoTracking()
            .SingleAsync(load => load.BulkLoadId == bulkLoadId, ct);
    }
}
