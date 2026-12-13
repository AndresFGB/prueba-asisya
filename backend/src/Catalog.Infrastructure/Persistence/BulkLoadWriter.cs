using Catalog.Application.BulkLoads;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace Catalog.Infrastructure.Persistence;

/// <summary>
/// Un lote = una transacción: COPY binario a Products y actualización de los contadores de
/// BulkLoads (R23NF, R01NF, diseño D5).
/// </summary>
public class BulkLoadWriter(CatalogDbContext context) : IBulkLoadWriter
{
    private const string CopySql = """
        COPY "Products"
            ("ProductName","CategoryId","QuantityPerUnit","UnitPrice",
             "UnitsInStock","UnitsOnOrder","ReorderLevel","Discontinued","BulkLoadId",
             "LoadPosition","CreatedBy","CreatedAt")
        FROM STDIN (FORMAT BINARY)
        """;

    public async Task WriteBatchAsync(
        int bulkLoadId,
        IReadOnlyList<Product> products,
        CancellationToken ct)
    {
        if (products.Any(product => product.CategoryId is null
            || product.QuantityPerUnit is null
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

        await context.Database.OpenConnectionAsync(ct);
        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        var connection = (NpgsqlConnection)context.Database.GetDbConnection();
        await using (var importer = await connection.BeginBinaryImportAsync(CopySql, ct))
        {
            foreach (var product in products)
            {
                await importer.StartRowAsync(ct);
                await importer.WriteAsync(product.ProductName, NpgsqlDbType.Varchar, ct);
                await importer.WriteAsync(product.CategoryId!.Value, NpgsqlDbType.Integer, ct);
                await importer.WriteAsync(product.QuantityPerUnit!, NpgsqlDbType.Varchar, ct);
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

        var updated = await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"BulkLoads\" SET \"ConfirmedBatches\" = \"ConfirmedBatches\" + 1, \"Inserted\" = \"Inserted\" + {products.Count} WHERE \"BulkLoadId\" = {bulkLoadId} AND \"Status\" = 'EnProceso'",
            ct);

        if (updated != 1)
        {
            throw new InvalidOperationException($"La carga {bulkLoadId} no está EnProceso.");
        }

        await transaction.CommitAsync(ct);
    }

    private static Task WriteNullableAsync<T>(
        NpgsqlBinaryImporter importer,
        T? value,
        NpgsqlDbType type,
        CancellationToken ct)
        where T : struct =>
        value is { } present ? importer.WriteAsync(present, type, ct) : importer.WriteNullAsync(ct);

    public async Task CompleteAsync(int bulkLoadId, DateTime nowUtc, CancellationToken ct) =>
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"BulkLoads\" SET \"Status\" = 'Completada', \"FinishedAt\" = {nowUtc} WHERE \"BulkLoadId\" = {bulkLoadId} AND \"Status\" = 'EnProceso'",
            ct);

    public async Task FailAsync(int bulkLoadId, DateTime nowUtc, CancellationToken ct) =>
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"BulkLoads\" SET \"Status\" = 'Fallida', \"FinishedAt\" = {nowUtc} WHERE \"BulkLoadId\" = {bulkLoadId} AND \"Status\" = 'EnProceso'",
            ct);
}
