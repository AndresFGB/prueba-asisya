using Catalog.Application.BulkLoads;
using Catalog.Application.Categories;
using Catalog.Domain.Entities;
using Moq;

namespace Catalog.UnitTests.BulkLoads;

/// <summary>Procesamiento por lotes con reloj, generador y escritor simulados (R05F, R23NF, S-18).</summary>
public class BulkLoadProcessorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICategoryRepository> _categories = new(MockBehavior.Strict);
    private readonly Mock<IProductGenerator> _generator = new(MockBehavior.Strict);
    private readonly Mock<IBulkLoadWriter> _writer = new(MockBehavior.Strict);
    private readonly Mock<TimeProvider> _clock = new(MockBehavior.Strict);

    public BulkLoadProcessorTests()
    {
        _clock.Setup(clock => clock.GetUtcNow()).Returns(Now);
    }

    [Fact]
    public async Task Process_writes_every_batch_from_the_confirmed_count_and_completes()
    {
        var load = Load(requested: 10_001, batchSize: 5_000, confirmedBatches: 0);
        SetupCategories();
        var sizes = new List<int>();
        var written = new List<int>();
        SetupGenerator(sizes);
        _writer.Setup(writer => writer.WriteBatchAsync(
                5, It.IsAny<IReadOnlyList<Product>>(), It.IsAny<CancellationToken>()))
            .Callback<int, IReadOnlyList<Product>, CancellationToken>(
                (_, products, _) => written.Add(products.Count))
            .Returns(Task.CompletedTask);
        _writer.Setup(writer => writer.CompleteAsync(5, Now.UtcDateTime, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await Service().ProcessAsync(load, CancellationToken.None);

        Assert.Equal([5_000, 5_000, 1], sizes);
        Assert.Equal([5_000, 5_000, 1], written);
        _writer.Verify(
            writer => writer.WriteBatchAsync(5, It.IsAny<IReadOnlyList<Product>>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));
        _writer.Verify(
            writer => writer.CompleteAsync(5, Now.UtcDateTime, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task A_failure_on_the_second_batch_marks_the_load_failed_and_propagates()
    {
        var load = Load(requested: 10_001, batchSize: 5_000, confirmedBatches: 0);
        SetupCategories();
        SetupGenerator([]);
        _writer.SetupSequence(writer => writer.WriteBatchAsync(
                5, It.IsAny<IReadOnlyList<Product>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .ThrowsAsync(new InvalidOperationException());
        _writer.Setup(writer => writer.FailAsync(5, Now.UtcDateTime, CancellationToken.None))
            .Returns(Task.CompletedTask);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Service().ProcessAsync(load, CancellationToken.None));

        _writer.Verify(
            writer => writer.WriteBatchAsync(5, It.IsAny<IReadOnlyList<Product>>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        _writer.Verify(
            writer => writer.FailAsync(5, Now.UtcDateTime, CancellationToken.None),
            Times.Once);
        _writer.Verify(
            writer => writer.CompleteAsync(5, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Cancellation_does_not_change_the_load_state_and_propagates()
    {
        var load = Load(requested: 10_001, batchSize: 5_000, confirmedBatches: 0);
        SetupCategories();
        SetupGenerator([]);
        _writer.Setup(writer => writer.WriteBatchAsync(
                5, It.IsAny<IReadOnlyList<Product>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => Service().ProcessAsync(load, CancellationToken.None));

        _writer.Verify(
            writer => writer.FailAsync(5, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _writer.Verify(
            writer => writer.CompleteAsync(5, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Missing_cloud_marks_the_load_failed_without_writing()
    {
        var load = Load(requested: 10_001, batchSize: 5_000, confirmedBatches: 0);
        _categories.Setup(repository => repository.FindByNameAsync(
                BulkLoadCategories.ServersName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 10, CategoryName = "SERVIDORES" });
        _categories.Setup(repository => repository.FindByNameAsync(
                BulkLoadCategories.CloudName, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);
        _writer.Setup(writer => writer.FailAsync(5, Now.UtcDateTime, CancellationToken.None))
            .Returns(Task.CompletedTask);

        await Service().ProcessAsync(load, CancellationToken.None);

        _writer.Verify(
            writer => writer.FailAsync(5, Now.UtcDateTime, CancellationToken.None),
            Times.Once);
        _writer.Verify(
            writer => writer.WriteBatchAsync(5, It.IsAny<IReadOnlyList<Product>>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _writer.Verify(
            writer => writer.CompleteAsync(5, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Process_only_writes_the_batches_missing_after_the_confirmed_ones()
    {
        var load = Load(requested: 12_000, batchSize: 5_000, confirmedBatches: 2);
        SetupCategories();
        var sizes = new List<int>();
        SetupGenerator(sizes);
        _writer.Setup(writer => writer.WriteBatchAsync(
                5, It.IsAny<IReadOnlyList<Product>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _writer.Setup(writer => writer.CompleteAsync(5, Now.UtcDateTime, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await Service().ProcessAsync(load, CancellationToken.None);

        Assert.Equal([2_000], sizes);
        _writer.Verify(
            writer => writer.WriteBatchAsync(5, It.IsAny<IReadOnlyList<Product>>(), It.IsAny<CancellationToken>()),
            Times.Once);
        _writer.Verify(
            writer => writer.CompleteAsync(5, Now.UtcDateTime, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private BulkLoadProcessor Service() =>
        new(_categories.Object, _generator.Object, _writer.Object, _clock.Object);

    private static BulkLoad Load(int requested, int batchSize, int confirmedBatches) =>
        new()
        {
            BulkLoadId = 5,
            Status = BulkLoadStatus.EnProceso,
            Requested = requested,
            BatchSize = batchSize,
            TotalBatches = (requested + batchSize - 1) / batchSize,
            ConfirmedBatches = confirmedBatches,
        };

    private void SetupCategories()
    {
        _categories.Setup(repository => repository.FindByNameAsync(
                BulkLoadCategories.ServersName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 10, CategoryName = "SERVIDORES" });
        _categories.Setup(repository => repository.FindByNameAsync(
                BulkLoadCategories.CloudName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 20, CategoryName = "CLOUD" });
    }

    private void SetupGenerator(List<int> sizes)
    {
        _generator.Setup(generator => generator.Generate(
                It.IsAny<int>(), 5, It.IsAny<BulkLoadCategories>()))
            .Callback<int, int, BulkLoadCategories>((count, _, _) => sizes.Add(count))
            .Returns((int count, int _, BulkLoadCategories _) =>
                (IReadOnlyList<Product>)Enumerable.Range(0, count)
                    .Select(_ => new Product { BulkLoadId = 5 })
                    .ToArray());
    }
}
