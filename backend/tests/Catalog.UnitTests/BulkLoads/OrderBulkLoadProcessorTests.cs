using Catalog.Application.BulkLoads;
using Catalog.Application.Caching;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Moq;

namespace Catalog.UnitTests.BulkLoads;

/// <summary>Lotes de órdenes con reloj, generador y persistencia simulados (R71F, R23NF).</summary>
public class OrderBulkLoadProcessorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);
    private static readonly OrderSeedData Data = new([1], [1], [1]);

    private readonly Mock<IOrderGenerator> _generator = new(MockBehavior.Strict);
    private readonly Mock<IOrderBulkLoadStore> _store = new(MockBehavior.Strict);
    private readonly Mock<IBulkLoadWriter> _writer = new(MockBehavior.Strict);
    private readonly Mock<ICatalogCache> _cache = new();
    private readonly Mock<TimeProvider> _clock = new(MockBehavior.Strict);

    public OrderBulkLoadProcessorTests()
    {
        _clock.Setup(clock => clock.GetUtcNow()).Returns(Now);
    }

    [Fact]
    public async Task Process_writes_every_batch_with_its_positions_and_finishes()
    {
        _store.Setup(store => store.GetSeedDataAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Data);
        var batches = new List<(int Size, int First)>();
        _generator.Setup(generator => generator.Generate(It.IsAny<int>(), It.IsAny<int>(), Data, Now.UtcDateTime))
            .Callback<int, int, OrderSeedData, DateTime>((size, first, _, _) => batches.Add((size, first)))
            .Returns([]);
        _store.Setup(store => store.WriteBatchAsync(
                It.IsAny<BulkBatch>(), It.IsAny<IReadOnlyList<OrderDraft>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([31]);
        Finishes();

        await Processor().ProcessAsync(Load(), CancellationToken.None);

        Assert.Equal([(5_000, 1), (5_000, 5_001), (1, 10_001)], batches);
        _cache.Verify(cache => cache.Remove(CatalogCacheKeys.Product(31)), Times.Exactly(3));
    }

    [Fact]
    public async Task A_failing_batch_is_recorded_and_the_load_is_finished()
    {
        _store.Setup(store => store.GetSeedDataAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Data);
        _generator.Setup(generator => generator.Generate(It.IsAny<int>(), It.IsAny<int>(), Data, Now.UtcDateTime))
            .Returns([]);
        _store.Setup(store => store.WriteBatchAsync(
                It.IsAny<BulkBatch>(), It.IsAny<IReadOnlyList<OrderDraft>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());
        _writer.Setup(writer => writer.FailBatchAsync(
                It.IsAny<BulkBatch>(), BulkLoadProcessor.BatchFailed, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Finishes();

        await Processor().ProcessAsync(Load(), CancellationToken.None);

        _writer.Verify(
            writer => writer.FailBatchAsync(
                It.IsAny<BulkBatch>(), BulkLoadProcessor.BatchFailed, It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));
        _writer.VerifyAll();
    }

    private void Finishes()
    {
        _writer.Setup(writer => writer.RenewLeaseAsync(5, "r1", It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _writer.Setup(writer => writer.FinishAsync(5, "r1", Now.UtcDateTime, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private static BulkLoad Load() =>
        new() { BulkLoadId = 5, ProcessedBy = "r1", Requested = 10_001, BatchSize = 5_000, TotalBatches = 3 };

    private OrderBulkLoadProcessor Processor() =>
        new(
            _generator.Object,
            _store.Object,
            _writer.Object,
            _cache.Object,
            Microsoft.Extensions.Options.Options.Create(new BulkLoadOptions()),
            _clock.Object);
}
