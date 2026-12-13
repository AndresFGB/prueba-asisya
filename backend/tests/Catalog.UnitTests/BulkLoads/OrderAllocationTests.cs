using Catalog.Application.BulkLoads;

namespace Catalog.UnitTests.BulkLoads;

/// <summary>Reparto de existencias de un lote (R71F, R42NF, R43NF).</summary>
public class OrderAllocationTests
{
    [Fact]
    public void Orders_take_stock_in_position_order_and_never_below_zero()
    {
        var stock = new Dictionary<int, ProductStock>
        {
            [1] = new(5, 2m, false),
            [2] = new(100, 3m, false),
            [3] = new(100, 1m, true),
        };

        var result = OrderAllocation.Allocate(
            7,
            2,
            [
                Draft(2, (1, 3)),
                Draft(1, (1, 3)),
                Draft(3, (2, 4), (1, 3)),
                Draft(4, (1, 2), (2, 1)),
                Draft(5, (3, 1)),
                Draft(6, (4, 1)),
            ],
            stock);

        Assert.Equal(2, result.Orders.Count);
        Assert.Equal(5, result.SoldUnits[1]);
        // La orden 3 falla por el producto 1: tampoco toma del 2.
        Assert.Equal(1, result.SoldUnits[2]);
        Assert.Equal(2m, result.Orders[0].Details.Single().UnitPrice);
        Assert.Equal(
            [
                (2, OrderAllocation.InsufficientStock),
                (3, OrderAllocation.InsufficientStock),
                (5, OrderAllocation.ProductDiscontinued),
                (6, OrderAllocation.ProductNotFound),
            ],
            result.Errors.Select(error => (error.Position, error.Code)));
        Assert.All(result.Errors, error => Assert.Equal((7, 2), (error.BulkLoadId, error.BatchNumber)));
    }

    private static OrderDraft Draft(int position, params (int ProductId, int Quantity)[] lines) =>
        new(position, 1, 1, default, [.. lines.Select(line => new OrderDraftLine(line.ProductId, (short)line.Quantity))]);
}
