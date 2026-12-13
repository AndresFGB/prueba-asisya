using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>Estado de un producto al empezar el lote.</summary>
public sealed record ProductStock(int Units, decimal UnitPrice, bool Discontinued);

/// <summary>Reparto de las existencias de un lote entre sus órdenes.</summary>
public sealed record OrderAllocationResult(
    IReadOnlyList<Order> Orders,
    IReadOnlyList<BulkLoadError> Errors,
    IReadOnlyDictionary<int, int> SoldUnits);

public static class OrderAllocation
{
    public const string ProductNotFound = "ProductoNoExiste";
    public const string ProductDiscontinued = "ProductoDescontinuado";
    public const string InsufficientStock = "ExistenciasInsuficientes";

    /// <summary>
    /// En orden de posición, cada orden entra completa o no entra (R42NF) y nunca vende más de lo
    /// que queda (R43NF).
    /// </summary>
    public static OrderAllocationResult Allocate(
        int bulkLoadId,
        int batchNumber,
        IReadOnlyList<OrderDraft> drafts,
        IReadOnlyDictionary<int, ProductStock> stock)
    {
        var orders = new List<Order>(drafts.Count);
        var errors = new List<BulkLoadError>();
        var sold = new Dictionary<int, int>();

        foreach (var draft in drafts.OrderBy(draft => draft.Position))
        {
            var failure = draft.Lines
                .Select(line => Check(line, stock, sold))
                .FirstOrDefault(error => error is not null);

            if (failure is not null)
            {
                failure.BulkLoadId = bulkLoadId;
                failure.BatchNumber = batchNumber;
                failure.Position = draft.Position;
                errors.Add(failure);
                continue;
            }

            foreach (var line in draft.Lines)
            {
                sold[line.ProductId] = sold.GetValueOrDefault(line.ProductId) + line.Quantity;
            }

            orders.Add(new Order
            {
                CustomerId = draft.CustomerId,
                EmployeeId = draft.EmployeeId,
                OrderDate = draft.OrderDate,
                Status = OrderStatus.Pendiente,
                Details =
                [
                    .. draft.Lines.Select(line => new OrderDetail
                    {
                        ProductId = line.ProductId,
                        Quantity = line.Quantity,
                        UnitPrice = stock[line.ProductId].UnitPrice,
                    }),
                ],
            });
        }

        return new(orders, errors, sold);
    }

    private static BulkLoadError? Check(
        OrderDraftLine line,
        IReadOnlyDictionary<int, ProductStock> stock,
        Dictionary<int, int> sold)
    {
        if (!stock.TryGetValue(line.ProductId, out var product))
        {
            return Error(ProductNotFound, $"El producto {line.ProductId} no existe.", "ProductId");
        }

        if (product.Discontinued)
        {
            return Error(ProductDiscontinued, $"El producto {line.ProductId} está descontinuado.", "ProductId");
        }

        return product.Units - sold.GetValueOrDefault(line.ProductId) < line.Quantity
            ? Error(InsufficientStock, $"No hay existencias suficientes del producto {line.ProductId}.", "Quantity")
            : null;
    }

    private static BulkLoadError Error(string code, string message, string field) =>
        new() { Code = code, Message = message, Field = field };
}
