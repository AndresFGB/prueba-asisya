using Catalog.Application.BulkLoads;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;

namespace Catalog.Infrastructure.Persistence;

/// <summary>
/// Un lote = una transacción: COPY binario a Products y avance de la carga (R23NF, R01NF). La
/// primera sentencia bloquea la fila de la carga: nadie puede quitarla a mitad de un lote.
/// </summary>
public class BulkLoadWriter(CatalogDbContext context) : IBulkLoadWriter
{
    private const string Savepoint = "filas";

    private const string CopySql = """
        COPY "Products"
            ("ProductName","CategoryId","SupplierId","QuantityPerUnit","UnitPrice",
             "UnitsInStock","UnitsOnOrder","ReorderLevel","Discontinued","BulkLoadId",
             "LoadPosition","CreatedBy","CreatedAt")
        FROM STDIN (FORMAT BINARY)
        """;

    public async Task<bool?> RenewLeaseAsync(
        int bulkLoadId,
        string owner,
        DateTime leaseUntil,
        CancellationToken ct)
    {
        var owned = context.BulkLoads.Where(load => load.BulkLoadId == bulkLoadId
            && load.Status == BulkLoadStatus.EnProceso
            && load.ProcessedBy == owner);

        var renewed = await owned.ExecuteUpdateAsync(
            setters => setters.SetProperty(load => load.LeaseUntil, leaseUntil),
            ct);

        return renewed == 0 ? null : await owned.Select(load => load.CancelRequested).SingleAsync(ct);
    }

    public async Task WriteBatchAsync(
        BulkBatch batch,
        IReadOnlyList<Product> products,
        IReadOnlyList<BulkLoadError> rejected,
        CancellationToken ct)
    {
        if (products.Any(product => product.CategoryId is null
            || product.UnitPrice is null
            || product.UnitsInStock is null
            || product.UnitsOnOrder is null
            || product.ReorderLevel is null
            || product.Discontinued is null))
        {
            throw new ArgumentException(
                "El producto debe tener los campos del lote antes de escribirlo.",
                nameof(products));
        }

        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        var confirmed = await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE "BulkLoads"
            SET "DoneBatches" = array_append("DoneBatches", {batch.Number}),
                "ConfirmedBatches" = "ConfirmedBatches" + 1
            WHERE "BulkLoadId" = {batch.BulkLoadId} AND "Status" = 'EnProceso' AND "ProcessedBy" = {batch.Owner}
              AND NOT ({batch.Number} = ANY("DoneBatches"))
            """,
            ct);
        if (confirmed == 0)
        {
            return;
        }

        var errors = rejected
            .Select(error => Error(batch, error.Position, error.Field, error.Code, error.Message))
            .ToList();
        var inserted = await CopyIsolatingAsync(transaction, batch, products, 0, products.Count, errors, ct);
        var failed = products.Count - inserted + rejected.Count;

        // Un lote sin ninguna fila válida no queda confirmado: se puede reintentar.
        var unconfirmed = inserted == 0 && failed > 0;
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE "BulkLoads"
            SET "Inserted" = "Inserted" + {inserted}, "Failed" = "Failed" + {failed},
                "DoneBatches" = CASE WHEN {unconfirmed}
                    THEN array_remove("DoneBatches", {batch.Number}) ELSE "DoneBatches" END,
                "ConfirmedBatches" = "ConfirmedBatches" - CASE WHEN {unconfirmed} THEN 1 ELSE 0 END
            WHERE "BulkLoadId" = {batch.BulkLoadId}
            """,
            ct);
        await SaveErrorsAsync(batch, [.. errors.OrderBy(error => error.Position)], ct);
        await transaction.CommitAsync(ct);
    }

    public async Task FailBatchAsync(BulkBatch batch, string code, string message, CancellationToken ct)
    {
        // Lo que el lote revertido dejó pendiente no se puede guardar con el error.
        context.ChangeTracker.Clear();
        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        var updated = await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE "BulkLoads" SET "Failed" = "Failed" + {batch.Size}
            WHERE "BulkLoadId" = {batch.BulkLoadId} AND "Status" = 'EnProceso' AND "ProcessedBy" = {batch.Owner}
              AND NOT ({batch.Number} = ANY("DoneBatches"))
            """,
            ct);
        if (updated == 0)
        {
            return;
        }

        await SaveErrorsAsync(batch, [Error(batch, batch.FirstRow, null, code, message)], ct);
        await transaction.CommitAsync(ct);
    }

    public async Task FinishAsync(int bulkLoadId, string owner, DateTime nowUtc, CancellationToken ct) =>
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE "BulkLoads"
            SET "Status" = CASE
                    WHEN cardinality("DoneBatches") = "TotalBatches" THEN 'Completada'
                    WHEN "CancelRequested" THEN 'Cancelada'
                    WHEN cardinality("DoneBatches") > 0 THEN 'Parcial'
                    ELSE 'Fallida'
                END,
                "FinishedAt" = {nowUtc}, "LeaseUntil" = NULL
            WHERE "BulkLoadId" = {bulkLoadId} AND "Status" = 'EnProceso' AND "ProcessedBy" = {owner}
            """,
            ct);

    /// <summary>
    /// Si la base rechaza un tramo por sus datos, lo parte por la mitad hasta dar con la fila (R45NF).
    /// Devuelve las filas insertadas.
    /// </summary>
    private async Task<int> CopyIsolatingAsync(
        IDbContextTransaction transaction,
        BulkBatch batch,
        IReadOnlyList<Product> products,
        int start,
        int count,
        List<BulkLoadError> errors,
        CancellationToken ct)
    {
        await transaction.CreateSavepointAsync(Savepoint, ct);
        try
        {
            await CopyAsync(products, start, count, ct);
            await transaction.ReleaseSavepointAsync(Savepoint, ct);
            return count;
        }
        catch (PostgresException exception) when (IsRowData(exception.SqlState))
        {
            await transaction.RollbackToSavepointAsync(Savepoint, ct);
            await transaction.ReleaseSavepointAsync(Savepoint, ct);

            if (count == 1)
            {
                errors.Add(Error(
                    batch,
                    products[start].LoadPosition ?? batch.FirstRow + start,
                    Column(exception),
                    exception.SqlState,
                    exception.MessageText));
                return 0;
            }

            var half = count / 2;
            return await CopyIsolatingAsync(transaction, batch, products, start, half, errors, ct)
                + await CopyIsolatingAsync(transaction, batch, products, start + half, count - half, errors, ct);
        }
    }

    /// <summary>Error de datos o de restricción de la fila; una llave foránea rota afecta a todas.</summary>
    private static bool IsRowData(string sqlState) =>
        sqlState.StartsWith("22", StringComparison.Ordinal)
        || sqlState is PostgresErrorCodes.NotNullViolation
            or PostgresErrorCodes.CheckViolation
            or PostgresErrorCodes.UniqueViolation;

    /// <summary>En un COPY, la columna viene en el contexto del error.</summary>
    private static string? Column(PostgresException exception)
    {
        const string Marker = "column ";
        var where = exception.Where ?? string.Empty;
        var at = where.IndexOf(Marker, StringComparison.Ordinal);
        var column = exception.ColumnName
            ?? (at < 0 ? null : where[(at + Marker.Length)..].Split(':', ',', '\n')[0].Trim());

        return column is null ? null : Fit(column, BulkLoadError.FieldMaxLength);
    }

    private async Task CopyAsync(IReadOnlyList<Product> products, int start, int count, CancellationToken ct)
    {
        var connection = (NpgsqlConnection)context.Database.GetDbConnection();
        await using var importer = await connection.BeginBinaryImportAsync(CopySql, ct);
        for (var index = start; index < start + count; index++)
        {
            var product = products[index];
            await importer.StartRowAsync(ct);
            await importer.WriteAsync(product.ProductName, NpgsqlDbType.Varchar, ct);
            await importer.WriteAsync(product.CategoryId!.Value, NpgsqlDbType.Integer, ct);
            await WriteNullableAsync(importer, product.SupplierId, NpgsqlDbType.Integer, ct);
            if (product.QuantityPerUnit is { } quantity)
            {
                await importer.WriteAsync(quantity, NpgsqlDbType.Varchar, ct);
            }
            else
            {
                await importer.WriteNullAsync(ct);
            }

            await importer.WriteAsync(product.UnitPrice!.Value, NpgsqlDbType.Numeric, ct);
            await importer.WriteAsync(product.UnitsInStock!.Value, NpgsqlDbType.Smallint, ct);
            await importer.WriteAsync(product.UnitsOnOrder!.Value, NpgsqlDbType.Smallint, ct);
            await importer.WriteAsync(product.ReorderLevel!.Value, NpgsqlDbType.Smallint, ct);
            await importer.WriteAsync(product.Discontinued!.Value, NpgsqlDbType.Boolean, ct);
            await importer.WriteAsync(product.BulkLoadId!.Value, NpgsqlDbType.Integer, ct);
            await WriteNullableAsync(importer, product.LoadPosition, NpgsqlDbType.Integer, ct);
            await WriteNullableAsync(importer, product.CreatedBy, NpgsqlDbType.Integer, ct);
            await WriteNullableAsync(importer, product.CreatedAt, NpgsqlDbType.TimestampTz, ct);
        }

        await importer.CompleteAsync(ct);
    }

    /// <summary>El tope es por carga (S-09): se guardan los que aún quepan.</summary>
    private async Task SaveErrorsAsync(BulkBatch batch, IReadOnlyList<BulkLoadError> errors, CancellationToken ct)
    {
        if (errors.Count == 0)
        {
            return;
        }

        var saved = await context.BulkLoadErrors.CountAsync(error => error.BulkLoadId == batch.BulkLoadId, ct);
        context.BulkLoadErrors.AddRange(errors.Take(Math.Max(0, batch.MaxErrors - saved)));
        await context.SaveChangesAsync(ct);

        // El siguiente lote usa el mismo contexto.
        context.ChangeTracker.Clear();
    }

    private static BulkLoadError Error(BulkBatch batch, int position, string? field, string code, string message) =>
        new()
        {
            BulkLoadId = batch.BulkLoadId,
            BatchNumber = batch.Number,
            Position = position,
            Field = field,
            Code = Fit(code, BulkLoadError.CodeMaxLength),
            Message = Fit(message, BulkLoadError.MessageMaxLength),
        };

    private static string Fit(string value, int length) => value.Length <= length ? value : value[..length];

    private static Task WriteNullableAsync<T>(
        NpgsqlBinaryImporter importer,
        T? value,
        NpgsqlDbType type,
        CancellationToken ct)
        where T : struct =>
        value is { } present ? importer.WriteAsync(present, type, ct) : importer.WriteNullAsync(ct);
}
