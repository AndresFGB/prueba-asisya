using Catalog.Domain.Entities;

namespace Catalog.UnitTests.Orders;

/// <summary>Total de la orden (R66F).</summary>
public class OrderTests
{
    [Fact]
    public void Total_adds_quantity_times_price_minus_discount_and_ignores_freight()
    {
        var order = new Order
        {
            Freight = 50m,
            Details =
            [
                new OrderDetail { Quantity = 2, UnitPrice = 10m, Discount = 0.1m },
                new OrderDetail { Quantity = 3, UnitPrice = 1.5m },
            ],
        };

        Assert.Equal(22.5m, order.Total);
    }
}
