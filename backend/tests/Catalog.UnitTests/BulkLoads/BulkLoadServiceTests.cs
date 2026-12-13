using Catalog.Application.BulkLoads;
using Catalog.Application.Categories;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Catalog.UnitTests.Audit;
using Microsoft.Extensions.Options;
using Moq;

namespace Catalog.UnitTests.BulkLoads;

/// <summary>Solicitud y consulta de cargas con el reloj y los repositorios simulados (R05F, R06F, R28F).</summary>
public class BulkLoadServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<IBulkLoadRepository> _loads = new(MockBehavior.Strict);
    private readonly Mock<ICategoryRepository> _categories = new(MockBehavior.Strict);
    private readonly Mock<IOrderBulkLoadStore> _orderStore = new(MockBehavior.Strict);
    private readonly Mock<TimeProvider> _clock = new(MockBehavior.Strict);

    public BulkLoadServiceTests()
    {
        _clock.Setup(clock => clock.GetUtcNow()).Returns(Now);
    }

    [Fact]
    public async Task Request_above_the_maximum_is_rejected_without_saving()
    {
        var result = await Service().RequestAsync(
            new GenerateBulkLoadRequest { Count = new BulkLoadOptions().MaxProducts + 1 },
            requestedBy: 42,
            CancellationToken.None);

        Assert.Equal(BulkLoadRequestStatus.CountAboveMaximum, result.Status);
        Assert.Null(result.Load);
        _loads.Verify(
            repository => repository.AddAsync(It.IsAny<BulkLoad>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Request_without_cloud_is_rejected_without_saving()
    {
        _categories.Setup(repository => repository.FindByNameAsync("SERVIDORES", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 10, CategoryName = "SERVIDORES" });
        _categories.Setup(repository => repository.FindByNameAsync("CLOUD", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        var result = await Service().RequestAsync(
            new GenerateBulkLoadRequest { Count = 10 },
            requestedBy: 42,
            CancellationToken.None);

        Assert.Equal(BulkLoadRequestStatus.MissingCategories, result.Status);
        Assert.Null(result.Load);
        _loads.Verify(
            repository => repository.AddAsync(It.IsAny<BulkLoad>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Request_with_both_categories_saves_a_pending_load()
    {
        SetupCategories();
        BulkLoad? saved = null;
        _loads.Setup(repository => repository.AddAsync(It.IsAny<BulkLoad>(), It.IsAny<CancellationToken>()))
            .Callback<BulkLoad, CancellationToken>((load, _) =>
            {
                load.BulkLoadId = 9;
                saved = load;
            })
            .Returns(Task.CompletedTask);

        var result = await Service().RequestAsync(
            new GenerateBulkLoadRequest { Count = 10_001 },
            requestedBy: 42,
            CancellationToken.None);

        Assert.Equal(BulkLoadRequestStatus.Accepted, result.Status);
        Assert.NotNull(result.Load);
        Assert.Equal(9, result.Load.BulkLoadId);
        Assert.Equal("Pendiente", result.Load.Status);

        Assert.NotNull(saved);
        Assert.Equal(42, saved.RequestedBy);
        Assert.Equal(10_001, saved.Requested);
        Assert.Equal(5_000, saved.BatchSize);
        Assert.Equal(3, saved.TotalBatches);
        Assert.Equal(Now.UtcDateTime, saved.RequestedAt);
        Assert.Equal(BulkLoadStatus.Pendiente, saved.Status);
    }

    [Fact]
    public async Task Get_of_an_unknown_id_returns_null()
    {
        _loads.Setup(repository => repository.FindAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((BulkLoad?)null);

        var response = await Service().GetAsync(99, CancellationToken.None);

        Assert.Null(response);
    }

    [Fact]
    public async Task Order_request_without_sales_data_is_rejected_without_saving()
    {
        _orderStore.Setup(store => store.HasSeedDataAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await Service().RequestOrdersAsync(
            new GenerateBulkLoadRequest { Count = 10 },
            requestedBy: 42,
            CancellationToken.None);

        Assert.Equal(BulkLoadRequestStatus.MissingSalesData, result.Status);
        _loads.Verify(
            repository => repository.AddAsync(It.IsAny<BulkLoad>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Order_request_saves_a_pending_load_of_orders()
    {
        _orderStore.Setup(store => store.HasSeedDataAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _loads.Setup(repository => repository.AddAsync(It.IsAny<BulkLoad>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await Service().RequestOrdersAsync(
            new GenerateBulkLoadRequest { Count = 10 },
            requestedBy: 42,
            CancellationToken.None);

        Assert.Equal(BulkLoadRequestStatus.Accepted, result.Status);
        Assert.Equal("Ordenes", result.Load!.Target);
    }

    [Fact]
    public async Task Get_of_a_load_with_failures_includes_its_errors()
    {
        _loads.Setup(repository => repository.FindAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BulkLoad { BulkLoadId = 9, Failed = 1 });
        _loads.Setup(repository => repository.ListErrorsAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new BulkLoadError { Position = 3, BatchNumber = 1, Code = "c", Message = "m" }]);

        var response = await Service().GetAsync(9, CancellationToken.None);

        Assert.Equal(3, Assert.Single(response!.Errors).Position);
    }

    private BulkLoadService Service() =>
        new(
            _loads.Object,
            _categories.Object,
            _orderStore.Object,
            Microsoft.Extensions.Options.Options.Create(new BulkLoadOptions()),
            _clock.Object,
            new FakeAuditTrail());

    private void SetupCategories()
    {
        _categories.Setup(repository => repository.FindByNameAsync("SERVIDORES", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 10, CategoryName = "SERVIDORES" });
        _categories.Setup(repository => repository.FindByNameAsync("CLOUD", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 20, CategoryName = "CLOUD" });
    }
}
