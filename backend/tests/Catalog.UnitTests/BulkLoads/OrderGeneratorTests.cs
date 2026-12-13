using Catalog.Application.BulkLoads;
using Moq;

namespace Catalog.UnitTests.BulkLoads;

/// <summary>Órdenes aleatorias con el generador aleatorio simulado (R71F).</summary>
public class OrderGeneratorTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);
    private static readonly OrderSeedData Data = new([11], [21], [31, 32, 33]);

    [Fact]
    public void Generate_numbers_the_orders_and_never_repeats_a_product()
    {
        var random = new Mock<IRandomSource>();
        var next = 0;
        random.Setup(source => source.Next(It.IsAny<int>(), It.IsAny<int>()))
            .Returns<int, int>((min, max) => min + (next++ % (max - min)));

        var orders = new OrderGenerator(random.Object).Generate(20, firstPosition: 5_001, Data, Now);

        Assert.Equal(Enumerable.Range(5_001, 20), orders.Select(order => order.Position));
        Assert.All(orders, order =>
        {
            Assert.Equal(11, order.CustomerId);
            Assert.Equal(21, order.EmployeeId);
            Assert.InRange(order.OrderDate, Now.AddDays(-OrderGenerator.DaysBack), Now);
            Assert.InRange(order.Lines.Count, 1, Data.ProductIds.Count);
            Assert.Equal(order.Lines.Count, order.Lines.DistinctBy(line => line.ProductId).Count());
            Assert.All(order.Lines, line => Assert.InRange(line.Quantity, (short)1, (short)OrderGenerator.MaxQuantity));
        });
    }
}
