using Catalog.Application.Audit;
using Catalog.Application.BulkLoads;
using Catalog.Application.Caching;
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
    private readonly Mock<IAuditContext> _context = new();
    private readonly Mock<IRandomSource> _random = new();
    private readonly Mock<ICatalogCache> _cache = new(MockBehavior.Strict);
    private readonly FakeAuditTrail _audit = new();
    private readonly Mock<IProductFileSource> _csv = new(MockBehavior.Strict);
    private readonly Mock<IImportFileStore> _files = new(MockBehavior.Strict);

    public BulkLoadServiceTests()
    {
        _clock.Setup(clock => clock.GetUtcNow()).Returns(Now);
        _context.Setup(context => context.IpAddress).Returns("10.0.0.7");
        _context.Setup(context => context.UserId).Returns(42);
        _random.Setup(random => random.Next(0, int.MaxValue)).Returns(1234);
        _csv.SetupGet(source => source.Source).Returns(BulkLoad.CsvSource);
        _csv.Setup(source => source.Accepts(It.IsAny<string>()))
            .Returns((string name) => name.EndsWith(".csv", StringComparison.Ordinal));
        _files.Setup(files => files.SaveAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>())).ReturnsAsync("a.dat");
        _files.Setup(files => files.Delete("a.dat"));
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
        Assert.Equal((1234, "10.0.0.7"), (saved.Seed, saved.SourceIp));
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

    [Fact]
    public async Task List_maps_the_page_with_the_configured_maximum()
    {
        _loads.Setup(repository => repository.ListAsync(20, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new[] { new BulkLoad { BulkLoadId = 3 } }, 21));

        var page = await Service().ListAsync(new BulkLoadListQuery { Page = 2 }, CancellationToken.None);

        Assert.Equal(3, Assert.Single(page!.Items).BulkLoadId);
        Assert.Equal((21, 2, 100_000), (page.TotalCount, page.TotalPages, page.MaxProducts));
        Assert.Null(await Service().ListAsync(new BulkLoadListQuery { PageSize = 101 }, CancellationToken.None));
    }

    [Theory]
    [InlineData(true, false, BulkLoadActionStatus.Done)]
    [InlineData(false, true, BulkLoadActionStatus.NotAllowed)]
    [InlineData(false, false, BulkLoadActionStatus.NotFound)]
    public async Task Cancel_and_retry_report_the_outcome_and_audit_it(
        bool applied,
        bool exists,
        BulkLoadActionStatus expected)
    {
        _loads.Setup(repository => repository.TryCancelAsync(9, Now.UtcDateTime, It.IsAny<CancellationToken>()))
            .ReturnsAsync(applied);
        _loads.Setup(repository => repository.TryRetryAsync(9, It.IsAny<CancellationToken>())).ReturnsAsync(applied);
        _loads.Setup(repository => repository.FindAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(applied || exists ? new BulkLoad { BulkLoadId = 9 } : null);

        var cancelled = await Service().CancelAsync(9, CancellationToken.None);
        var retried = await Service().RetryAsync(9, CancellationToken.None);

        Assert.Equal((expected, expected), (cancelled.Status, retried.Status));
        Assert.Equal(["Cancelar", "Reintentar"], _audit.Drafts.Select(draft => draft.Action));
        Assert.All(_audit.Drafts, draft => Assert.Equal(applied, draft.Failure is null));
    }

    [Fact]
    public async Task Undo_reports_both_counts_and_forgets_the_touched_products()
    {
        _loads.Setup(repository => repository.TryUndoAsync(9, 42, Now.UtcDateTime, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BulkLoadUndo([1, 2], [3]));
        _loads.Setup(repository => repository.FindAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BulkLoad { BulkLoadId = 9, Status = BulkLoadStatus.Deshecha });
        _cache.Setup(cache => cache.Remove(It.IsAny<string>()));

        var result = await Service().UndoAsync(9, " obsoleta ", CancellationToken.None);

        Assert.Equal((2, 1, "Deshecha"), (result.Response!.Deleted, result.Response.Discontinued, result.Response.Load.Status));
        Assert.Equal("obsoleta", Assert.Single(_audit.Drafts).Reason);
        _cache.Verify(cache => cache.Remove(It.IsAny<string>()), Times.Exactly(3));
    }

    [Fact]
    public async Task An_accepted_file_is_queued_and_kept()
    {
        Inspect(new FileInspection(10_001));
        BulkLoad? saved = null;
        _loads.Setup(repository => repository.AddAsync(It.IsAny<BulkLoad>(), It.IsAny<CancellationToken>()))
            .Callback<BulkLoad, CancellationToken>((load, _) => saved = load)
            .Returns(Task.CompletedTask);

        var result = await Service().ImportAsync(Stream.Null, "datos.csv", 42, CancellationToken.None);

        Assert.Equal(BulkLoadRequestStatus.Accepted, result.Status);
        Assert.Equal(("CSV", "a.dat", 10_001, 3), (saved!.Source, saved.FilePath, saved.Requested, saved.TotalBatches));
        _files.Verify(files => files.Delete(It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("Faltan columnas.", 1, BulkLoadRequestStatus.InvalidFile)]
    [InlineData(null, 100_001, BulkLoadRequestStatus.CountAboveMaximum)]
    public async Task A_rejected_file_is_deleted_without_a_load(string? problem, int records, BulkLoadRequestStatus expected)
    {
        Inspect(new FileInspection(records, problem));

        var result = await Service().ImportAsync(Stream.Null, "datos.csv", 42, CancellationToken.None);

        Assert.Equal(expected, result.Status);
        _files.Verify(files => files.Delete("a.dat"), Times.Once);
    }

    [Fact]
    public async Task Another_extension_is_not_even_stored()
    {
        var result = await Service().ImportAsync(Stream.Null, "datos.xlsx", 42, CancellationToken.None);

        Assert.Equal(BulkLoadRequestStatus.InvalidFile, result.Status);
        _files.Verify(files => files.SaveAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private void Inspect(FileInspection inspection) =>
        _csv.Setup(source => source.InspectAsync("a.dat", It.IsAny<CancellationToken>())).ReturnsAsync(inspection);

    private BulkLoadService Service() =>
        new(
            _loads.Object,
            _categories.Object,
            _orderStore.Object,
            Microsoft.Extensions.Options.Options.Create(new BulkLoadOptions()),
            _clock.Object,
            _audit,
            _context.Object,
            _random.Object,
            Microsoft.Extensions.Options.Options.Create(new PaginationOptions()),
            _cache.Object,
            [_csv.Object],
            _files.Object);

    private void SetupCategories()
    {
        _categories.Setup(repository => repository.FindByNameAsync("SERVIDORES", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 10, CategoryName = "SERVIDORES" });
        _categories.Setup(repository => repository.FindByNameAsync("CLOUD", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 20, CategoryName = "CLOUD" });
    }
}
