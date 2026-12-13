using Catalog.Application.Caching;
using Catalog.Application.Customers;
using Catalog.Application.Employees;
using Catalog.Application.Options;
using Catalog.Application.Orders;
using Catalog.Application.Shippers;
using Catalog.Domain.Entities;
using Moq;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace Catalog.UnitTests.Orders;

/// <summary>Casos de uso de las órdenes (R64F–R68F).</summary>
public class OrderServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 15, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IOrderRepository> _orders = new(MockBehavior.Strict);
    private readonly Mock<ICustomerRepository> _customers = new(MockBehavior.Strict);
    private readonly Mock<IEmployeeRepository> _employees = new(MockBehavior.Strict);
    private readonly Mock<IShipperRepository> _shippers = new(MockBehavior.Strict);
    private readonly Mock<ICatalogCache> _cache = new(MockBehavior.Strict);
    private readonly Mock<TimeProvider> _clock = new();

    public OrderServiceTests()
    {
        _clock.Setup(clock => clock.GetUtcNow()).Returns(Now);
        _customers.Setup(repository => repository.FindByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(new Customer { CustomerId = 1 });
        _customers.Setup(repository => repository.FindByIdAsync(9, CancellationToken.None))
            .ReturnsAsync((Customer?)null);
        _employees.Setup(repository => repository.FindByIdAsync(2, CancellationToken.None))
            .ReturnsAsync(new Employee { EmployeeId = 2 });
        _employees.Setup(repository => repository.FindByIdAsync(9, CancellationToken.None))
            .ReturnsAsync((Employee?)null);
    }

    [Fact]
    public async Task Create_places_a_pending_order_and_forgets_the_cached_products()
    {
        Order? placed = null;
        _orders.Setup(repository => repository.TryPlaceAsync(It.IsAny<Order>(), CancellationToken.None))
            .Callback<Order, CancellationToken>((order, _) =>
            {
                order.OrderId = 7;
                placed = order;
            })
            .ReturnsAsync(new OrderPlacement(OrderPlacementStatus.Placed));
        _orders.Setup(repository => repository.FindAsync(7, CancellationToken.None))
            .ReturnsAsync(() => placed);
        _cache.Setup(cache => cache.Remove("product:5"));

        var result = await Service().CreateAsync(Request(), CancellationToken.None);

        Assert.Equal(OrderWriteStatus.Saved, result.Status);
        Assert.Equal(("Pendiente", Now), (result.Order!.Status, result.Order.OrderDate));
        var line = Assert.Single(result.Order.Lines);
        Assert.Equal((5, (short)2, 0m), (line.ProductId, line.Quantity, line.Discount));
        _cache.Verify(cache => cache.Remove("product:5"), Times.Once);
    }

    [Theory]
    [InlineData(9, 2, OrderWriteStatus.CustomerNotFound)]
    [InlineData(1, 9, OrderWriteStatus.EmployeeNotFound)]
    public async Task Create_with_unknown_customer_or_seller_places_nothing(
        int customerId,
        int employeeId,
        OrderWriteStatus expected)
    {
        var request = Request();
        request.CustomerId = customerId;
        request.EmployeeId = employeeId;

        var result = await Service().CreateAsync(request, CancellationToken.None);

        Assert.Equal(expected, result.Status);
        _orders.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(OrderPlacementStatus.ProductNotFound, OrderWriteStatus.ProductNotFound)]
    [InlineData(OrderPlacementStatus.ProductDiscontinued, OrderWriteStatus.ProductDiscontinued)]
    [InlineData(OrderPlacementStatus.InsufficientStock, OrderWriteStatus.InsufficientStock)]
    public async Task Create_reports_the_line_that_failed(OrderPlacementStatus placement, OrderWriteStatus expected)
    {
        _orders.Setup(repository => repository.TryPlaceAsync(It.IsAny<Order>(), CancellationToken.None))
            .ReturnsAsync(new OrderPlacement(placement, 5));

        var result = await Service().CreateAsync(Request(), CancellationToken.None);

        Assert.Equal((expected, 5), (result.Status, result.ProductId));
        _cache.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task List_includes_both_end_days_and_parses_the_status()
    {
        OrderListFilter? received = null;
        _orders.Setup(repository => repository.ListAsync(It.IsAny<OrderListFilter>(), CancellationToken.None))
            .Callback<OrderListFilter, CancellationToken>((filter, _) => received = filter)
            .ReturnsAsync(((IReadOnlyList<Order>)[], 0));

        await Service().ListAsync(
            new OrderListQuery
            {
                Page = 2,
                PageSize = 10,
                Status = "despachada",
                From = new DateOnly(2026, 12, 1),
                To = new DateOnly(2026, 12, 31),
            },
            CancellationToken.None);

        Assert.Equal((10, 10, OrderStatus.Despachada), (received!.Offset, received.PageSize, received.Status));
        Assert.Equal(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), received.FromUtc);
        Assert.Equal(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc), received.BeforeUtc);
    }

    [Fact]
    public async Task List_rejects_a_page_larger_than_the_maximum()
    {
        Assert.Null(await Service().ListAsync(new OrderListQuery { PageSize = 101 }, CancellationToken.None));
    }

    [Fact]
    public async Task Ship_assigns_the_shipper_with_the_current_date()
    {
        _shippers.Setup(repository => repository.FindByIdAsync(3, CancellationToken.None))
            .ReturnsAsync(new Shipper { ShipperId = 3 });
        _orders.Setup(repository => repository.TryShipAsync(7, 3, Now, CancellationToken.None))
            .ReturnsAsync(OrderChangeStatus.Changed);
        _orders.Setup(repository => repository.FindAsync(7, CancellationToken.None))
            .ReturnsAsync(new Order { OrderId = 7, Status = OrderStatus.Despachada });

        var result = await Service().ShipAsync(7, new ShipOrderRequest { ShipperId = 3 }, CancellationToken.None);

        Assert.Equal("Despachada", result.Order!.Status);
    }

    [Fact]
    public async Task Ship_with_unknown_shipper_changes_nothing()
    {
        _shippers.Setup(repository => repository.FindByIdAsync(9, CancellationToken.None))
            .ReturnsAsync((Shipper?)null);

        var result = await Service().ShipAsync(7, new ShipOrderRequest { ShipperId = 9 }, CancellationToken.None);

        Assert.Equal(OrderWriteStatus.ShipperNotFound, result.Status);
        _orders.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(OrderChangeStatus.NotFound, OrderWriteStatus.OrderNotFound)]
    [InlineData(OrderChangeStatus.NotPending, OrderWriteStatus.NotPending)]
    [InlineData(OrderChangeStatus.StockOverflow, OrderWriteStatus.StockOverflow)]
    public async Task Cancel_reports_why_it_did_not_change(OrderChangeStatus change, OrderWriteStatus expected)
    {
        _orders.Setup(repository => repository.TryCancelAsync(7, CancellationToken.None)).ReturnsAsync(change);

        var result = await Service().CancelAsync(7, CancellationToken.None);

        Assert.Equal(expected, result.Status);
        _cache.VerifyNoOtherCalls();
    }

    private static CreateOrderRequest Request() => new()
    {
        CustomerId = 1,
        EmployeeId = 2,
        Lines = [new OrderLineRequest { ProductId = 5, Quantity = 2 }],
    };

    private OrderService Service() => new(
        _orders.Object,
        _customers.Object,
        _employees.Object,
        _shippers.Object,
        _cache.Object,
        OptionsFactory.Create(new PaginationOptions()),
        _clock.Object);
}
