using Catalog.Application.BulkLoads;
using Catalog.Application.Categories;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Moq;

namespace Catalog.UnitTests.BulkLoads;

/// <summary>Procesamiento por lotes con reloj, generador y escritor simulados (R05F, R23NF, R24NF, R31F).</summary>
public class BulkLoadProcessorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICategoryRepository> _categories = new(MockBehavior.Strict);
    private readonly Mock<IProductGenerator> _generator = new(MockBehavior.Strict);
    private readonly Mock<IRandomSourceFactory> _random = new(MockBehavior.Strict);
    private readonly Mock<IBulkLoadWriter> _writer = new(MockBehavior.Strict);
    private readonly Mock<TimeProvider> _clock = new(MockBehavior.Strict);
    private readonly List<BulkBatch> _written = [];
    private readonly List<string> _failures = [];
    private readonly List<int> _seeds = [];

    public BulkLoadProcessorTests()
    {
        _clock.Setup(clock => clock.GetUtcNow()).Returns(Now);
        _random.Setup(factory => factory.Create(It.IsAny<int>()))
            .Callback<int>(_seeds.Add)
            .Returns(Mock.Of<IRandomSource>());
        _generator.Setup(generator => generator.Generate(
                It.IsAny<int>(), 5, It.IsAny<BulkLoadCategories>(), It.IsAny<IRandomSource>()))
            .Returns((int count, int _, BulkLoadCategories _, IRandomSource _) =>
                Enumerable.Range(0, count).Select(_ => new Product()).ToArray());
        Lease(false);
        _writer.Setup(writer => writer.WriteBatchAsync(
                It.IsAny<BulkBatch>(), It.IsAny<IReadOnlyList<Product>>(),
                It.IsAny<IReadOnlyList<BulkLoadError>>(), It.IsAny<CancellationToken>()))
            .Callback<BulkBatch, IReadOnlyList<Product>, IReadOnlyList<BulkLoadError>, CancellationToken>((batch, products, _, _) =>
            {
                Assert.Equal(batch.FirstRow, products[0].LoadPosition);
                _written.Add(batch);
            })
            .Returns(Task.CompletedTask);
        _writer.Setup(writer => writer.FailBatchAsync(
                It.IsAny<BulkBatch>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<BulkBatch, string, string, CancellationToken>((batch, code, _, _) =>
                _failures.Add($"{batch.Number}:{code}"))
            .Returns(Task.CompletedTask);
        _writer.Setup(writer => writer.FinishAsync(5, "r1", Now.UtcDateTime, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        SetupCategories(cloud: true);
    }

    [Fact]
    public async Task Process_writes_every_batch_renewing_the_lease_and_finishes()
    {
        await Service().ProcessAsync(Load(), CancellationToken.None);

        Assert.Equal([(1, 1, 5_000), (2, 5_001, 5_000), (3, 10_001, 1)], _written.Select(b => (b.Number, b.FirstRow, b.Size)));
        _writer.Verify(
            writer => writer.RenewLeaseAsync(5, "r1", Now.UtcDateTime.AddSeconds(30), It.IsAny<CancellationToken>()),
            Times.Exactly(3));
        VerifyFinished(Times.Once());
    }

    [Fact]
    public async Task Process_only_writes_the_pending_batches_with_the_same_seed_as_before()
    {
        await Service().ProcessAsync(Load(), CancellationToken.None);
        var first = _seeds.ToArray();
        _seeds.Clear();
        _written.Clear();

        await Service().ProcessAsync(Load(1, 3), CancellationToken.None);

        Assert.Equal(2, Assert.Single(_written).Number);
        Assert.Equal(first[1], Assert.Single(_seeds));
        Assert.Equal(3, first.Distinct().Count());
    }

    [Fact]
    public async Task A_failing_batch_is_recorded_and_the_rest_are_still_written()
    {
        _writer.Setup(writer => writer.WriteBatchAsync(
                It.Is<BulkBatch>(batch => batch.Number == 2),
                It.IsAny<IReadOnlyList<Product>>(),
                It.IsAny<IReadOnlyList<BulkLoadError>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        await Service().ProcessAsync(Load(), CancellationToken.None);

        Assert.Equal([1, 3], _written.Select(batch => batch.Number));
        Assert.Equal(["2:LoteFallido"], _failures);
        VerifyFinished(Times.Once());
    }

    [Fact]
    public async Task Shutting_down_leaves_the_load_as_it_is()
    {
        _writer.Setup(writer => writer.WriteBatchAsync(
                It.IsAny<BulkBatch>(), It.IsAny<IReadOnlyList<Product>>(),
                It.IsAny<IReadOnlyList<BulkLoadError>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => Service().ProcessAsync(Load(), CancellationToken.None));

        Assert.Empty(_failures);
        VerifyFinished(Times.Never());
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(null, 0)]
    public async Task Cancelling_or_losing_the_lease_stops_before_the_next_batch(bool? lease, int finished)
    {
        Lease(lease);

        await Service().ProcessAsync(Load(), CancellationToken.None);

        Assert.Empty(_written);
        VerifyFinished(Times.Exactly(finished));
    }

    [Fact]
    public async Task Missing_cloud_fails_every_batch_without_writing()
    {
        SetupCategories(cloud: false);

        await Service().ProcessAsync(Load(), CancellationToken.None);

        Assert.Empty(_written);
        Assert.Equal(["1:SinCategorias", "2:SinCategorias", "3:SinCategorias"], _failures);
        VerifyFinished(Times.Once());
    }

    [Fact]
    public async Task The_source_of_the_load_is_used_without_knowing_its_format()
    {
        IReadOnlyList<Product> products = [new Product()];
        IReadOnlyList<BulkLoadError> rejected = [new() { Position = 3 }];
        var reader = new Mock<IProductReader>();
        reader.Setup(r => r.ReadAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(new ProductBatch(products, rejected));
        var other = new Mock<IProductSource>();
        other.SetupGet(source => source.Source).Returns("JSON");
        var load = Load();
        (load.Source, load.Requested, load.TotalBatches) = ("JSON", 2, 1);
        other.Setup(source => source.Open(load)).Returns(reader.Object);
        _writer.Setup(writer => writer.WriteBatchAsync(
                It.IsAny<BulkBatch>(), products, rejected, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await Processor(other.Object).ProcessAsync(load, CancellationToken.None);

        Assert.Equal(load.RequestedBy, products[0].CreatedBy);
        _writer.Verify(
            writer => writer.WriteBatchAsync(It.IsAny<BulkBatch>(), products, rejected, It.IsAny<CancellationToken>()),
            Times.Once);
        reader.Verify(r => r.DisposeAsync(), Times.Once);
    }

    private BulkLoadProcessor Service() =>
        Processor(new GeneratorProductSource(_categories.Object, _generator.Object, _random.Object));

    private BulkLoadProcessor Processor(IProductSource source) =>
        new(
            [source],
            _writer.Object,
            Microsoft.Extensions.Options.Options.Create(new BulkLoadOptions()),
            _clock.Object);

    private void Lease(bool? cancel) =>
        _writer.Setup(writer => writer.RenewLeaseAsync(5, "r1", It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cancel);

    private void VerifyFinished(Times times) =>
        _writer.Verify(
            writer => writer.FinishAsync(5, "r1", Now.UtcDateTime, It.IsAny<CancellationToken>()),
            times);

    private static BulkLoad Load(params int[] done) =>
        new()
        {
            BulkLoadId = 5,
            Source = BulkLoad.GeneratorSource,
            Status = BulkLoadStatus.EnProceso,
            ProcessedBy = "r1",
            Seed = 77,
            Requested = 10_001,
            BatchSize = 5_000,
            TotalBatches = 3,
            DoneBatches = done,
        };

    private void SetupCategories(bool cloud)
    {
        _categories.Setup(repository => repository.FindByNameAsync(
                BulkLoadCategories.ServersName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 10, CategoryName = "SERVIDORES" });
        _categories.Setup(repository => repository.FindByNameAsync(
                BulkLoadCategories.CloudName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cloud ? new Category { CategoryId = 20, CategoryName = "CLOUD" } : null);
    }
}
