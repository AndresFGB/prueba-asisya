namespace Catalog.Application.BulkLoads;

/// <summary>
/// Órdenes aleatorias (R71F, diseño D5). El orden de las llamadas a <see cref="IRandomSource"/>
/// es parte del contrato de las pruebas.
/// </summary>
public sealed class OrderGenerator(IRandomSource random) : IOrderGenerator
{
    public const int MaxLines = 5;
    public const int MaxQuantity = 10;
    public const int DaysBack = 365;

    public IReadOnlyList<OrderDraft> Generate(int count, int firstPosition, OrderSeedData data, DateTime nowUtc)
    {
        var orders = new List<OrderDraft>(count);
        for (var i = 0; i < count; i++)
        {
            var customerId = Pick(data.CustomerIds);
            var employeeId = Pick(data.EmployeeIds);
            var orderDate = nowUtc.AddSeconds(-random.Next(0, DaysBack * 86_400));

            var lineCount = random.Next(1, Math.Min(MaxLines, data.ProductIds.Count) + 1);
            var productIds = new HashSet<int>();
            var lines = new List<OrderDraftLine>(lineCount);
            while (lines.Count < lineCount)
            {
                var productId = Pick(data.ProductIds);
                if (productIds.Add(productId))
                {
                    lines.Add(new(productId, (short)random.Next(1, MaxQuantity + 1)));
                }
            }

            orders.Add(new(firstPosition + i, customerId, employeeId, orderDate, lines));
        }

        return orders;
    }

    private int Pick(IReadOnlyList<int> values) => values[random.Next(0, values.Count)];
}
