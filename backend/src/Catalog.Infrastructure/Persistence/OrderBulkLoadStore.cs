using Catalog.Application.BulkLoads;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace Catalog.Infrastructure.Persistence;

/// <summary>
/// Un lote de órdenes = una transacción: bloqueo de sus productos, reparto de existencias, COPY de
/// órdenes, líneas y errores, y avance de la carga (R23NF, R43NF, diseño D4). Los productos se
/// bloquean por identificador, igual que en <see cref="OrderRepository"/>.
/// </summary>
public class OrderBulkLoadStore(CatalogDbContext context) : IOrderBulkLoadStore
{
    public async Task<bool> HasSeedDataAsync(CancellationToken ct) =>
        await context.Customers.AnyAsync(ct)
        && await context.Employees.AnyAsync(ct)
        && await context.Products.AnyAsync(product => product.Discontinued != true, ct);

    public async Task<OrderSeedData> GetSeedDataAsync(CancellationToken ct) =>
        new(
            await context.Customers.OrderBy(customer => customer.CustomerId)
                .Select(customer => customer.CustomerId).ToListAsync(ct),
            await context.Employees.OrderBy(employee => employee.EmployeeId)
                .Select(employee => employee.EmployeeId).ToListAsync(ct),
            await context.Products.Where(product => product.Discontinued != true)
                .OrderBy(product => product.ProductId)
                .Select(product => product.ProductId).ToListAsync(ct));

    public async Task<IReadOnlyCollection<int>> WriteBatchAsync(
        BulkBatch batch,
        IReadOnlyList<OrderDraft> drafts,
        CancellationToken ct)
    {
        await context.Database.OpenConnectionAsync(ct);
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        var connection = (NpgsqlConnection)context.Database.GetDbConnection();

        // Primero la carga: si el lote ya se confirmó o cambió de dueño, no se toca nada (R25NF).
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
            return [];
        }

        var productIds = drafts.SelectMany(draft => draft.Lines).Select(line => line.ProductId).Distinct().ToArray();
        var stock = await LockProductsAsync(connection, productIds, ct);
        var allocation = OrderAllocation.Allocate(batch.BulkLoadId, batch.Number, drafts, stock);

        await SubtractStockAsync(connection, allocation.SoldUnits, ct);
        await AssignOrderIdsAsync(connection, allocation.Orders, ct);
        await CopyOrdersAsync(connection, allocation.Orders, ct);
        await CopyDetailsAsync(connection, allocation.Orders, ct);
        await InsertErrorsAsync(batch.BulkLoadId, allocation.Errors, batch.MaxErrors, ct);

        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE "BulkLoads"
            SET "Inserted" = "Inserted" + {allocation.Orders.Count}, "Failed" = "Failed" + {allocation.Errors.Count}
            WHERE "BulkLoadId" = {batch.BulkLoadId}
            """,
            ct);

        await transaction.CommitAsync(ct);

        return [.. allocation.SoldUnits.Keys];
    }

    private static async Task<Dictionary<int, ProductStock>> LockProductsAsync(
        NpgsqlConnection connection,
        int[] productIds,
        CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT "ProductId", "UnitsInStock", "UnitPrice", "Discontinued"
            FROM "Products"
            WHERE "ProductId" = ANY(@ids)
            ORDER BY "ProductId"
            FOR NO KEY UPDATE
            """,
            connection);
        command.Parameters.AddWithValue("ids", productIds);

        var stock = new Dictionary<int, ProductStock>(productIds.Length);
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            stock[reader.GetInt32(0)] = new(
                reader.IsDBNull(1) ? 0 : reader.GetInt16(1),
                reader.IsDBNull(2) ? 0m : reader.GetDecimal(2),
                !reader.IsDBNull(3) && reader.GetBoolean(3));
        }

        return stock;
    }

    private static async Task SubtractStockAsync(
        NpgsqlConnection connection,
        IReadOnlyDictionary<int, int> soldUnits,
        CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(
            """
            UPDATE "Products" AS p
            SET "UnitsInStock" = p."UnitsInStock" - sold.units
            FROM unnest(@ids, @units) AS sold(id, units)
            WHERE p."ProductId" = sold.id
            """,
            connection);
        command.Parameters.AddWithValue("ids", soldUnits.Keys.ToArray());
        command.Parameters.AddWithValue("units", soldUnits.Values.ToArray());
        await command.ExecuteNonQueryAsync(ct);
    }

    /// <summary>COPY no devuelve identificadores: se reservan de la secuencia antes.</summary>
    private static async Task AssignOrderIdsAsync(
        NpgsqlConnection connection,
        IReadOnlyList<Order> orders,
        CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT nextval(pg_get_serial_sequence('"Orders"', 'OrderId'))::int
            FROM generate_series(1, @count)
            """,
            connection);
        command.Parameters.AddWithValue("count", orders.Count);

        await using var reader = await command.ExecuteReaderAsync(ct);
        foreach (var order in orders)
        {
            await reader.ReadAsync(ct);
            order.OrderId = reader.GetInt32(0);
        }
    }

    private static async Task CopyOrdersAsync(
        NpgsqlConnection connection,
        IReadOnlyList<Order> orders,
        CancellationToken ct)
    {
        await using var importer = await connection.BeginBinaryImportAsync(
            """
            COPY "Orders" ("OrderId","CustomerId","EmployeeId","OrderDate","Freight","Status")
            FROM STDIN (FORMAT BINARY)
            """,
            ct);

        foreach (var order in orders)
        {
            await importer.StartRowAsync(ct);
            await importer.WriteAsync(order.OrderId, NpgsqlDbType.Integer, ct);
            await importer.WriteAsync(order.CustomerId!.Value, NpgsqlDbType.Integer, ct);
            await importer.WriteAsync(order.EmployeeId!.Value, NpgsqlDbType.Integer, ct);
            await importer.WriteAsync(order.OrderDate, NpgsqlDbType.TimestampTz, ct);
            await importer.WriteAsync(order.Freight, NpgsqlDbType.Numeric, ct);
            await importer.WriteAsync(order.Status.ToString(), NpgsqlDbType.Varchar, ct);
        }

        await importer.CompleteAsync(ct);
    }

    private static async Task CopyDetailsAsync(
        NpgsqlConnection connection,
        IReadOnlyList<Order> orders,
        CancellationToken ct)
    {
        await using var importer = await connection.BeginBinaryImportAsync(
            """
            COPY "OrderDetails" ("OrderId","ProductId","UnitPrice","Quantity","Discount")
            FROM STDIN (FORMAT BINARY)
            """,
            ct);

        foreach (var order in orders)
        {
            foreach (var detail in order.Details)
            {
                await importer.StartRowAsync(ct);
                await importer.WriteAsync(order.OrderId, NpgsqlDbType.Integer, ct);
                await importer.WriteAsync(detail.ProductId, NpgsqlDbType.Integer, ct);
                await importer.WriteAsync(detail.UnitPrice, NpgsqlDbType.Numeric, ct);
                await importer.WriteAsync(detail.Quantity, NpgsqlDbType.Smallint, ct);
                await importer.WriteAsync(detail.Discount, NpgsqlDbType.Numeric, ct);
            }
        }

        await importer.CompleteAsync(ct);
    }

    /// <summary>El tope es por carga (S-09): se guardan los que aún quepan.</summary>
    private async Task InsertErrorsAsync(
        int bulkLoadId,
        IReadOnlyList<BulkLoadError> errors,
        int maxErrors,
        CancellationToken ct)
    {
        if (errors.Count == 0)
        {
            return;
        }

        var saved = await context.BulkLoadErrors.CountAsync(error => error.BulkLoadId == bulkLoadId, ct);
        context.BulkLoadErrors.AddRange(errors.Take(Math.Max(0, maxErrors - saved)));
        await context.SaveChangesAsync(ct);

        // El siguiente lote usa el mismo contexto.
        context.ChangeTracker.Clear();
    }
}
