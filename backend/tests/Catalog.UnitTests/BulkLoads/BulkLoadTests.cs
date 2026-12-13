using Catalog.Domain.Entities;

namespace Catalog.UnitTests.BulkLoads;

/// <summary>Registro y cálculo de lotes de una carga masiva (R09I, R05F).</summary>
public class BulkLoadTests
{
    private static readonly DateTime RequestedAt = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(100_000, 5_000, 20)]
    [InlineData(10_001, 5_000, 3)]
    [InlineData(1, 5_000, 1)]
    [InlineData(5_000, 5_000, 1)]
    public void Request_computes_the_total_batches_rounding_up(int requested, int batchSize, int expected)
    {
        var load = BulkLoad.Request(1, requested, batchSize, RequestedAt);

        Assert.Equal(expected, load.TotalBatches);
    }

    [Fact]
    public void Request_starts_pending_with_the_generator_source_and_copies_its_inputs()
    {
        var load = BulkLoad.Request(42, 10_001, 5_000, RequestedAt);

        Assert.Equal(BulkLoadStatus.Pendiente, load.Status);
        Assert.Equal("Generador", load.Source);
        Assert.Equal(0, load.ConfirmedBatches);
        Assert.Equal(0, load.Inserted);
        Assert.Null(load.StartedAt);
        Assert.Equal(42, load.RequestedBy);
        Assert.Equal(10_001, load.Requested);
        Assert.Equal(5_000, load.BatchSize);
        Assert.Equal(RequestedAt, load.RequestedAt);
    }

    [Theory]
    [InlineData(0, 5_000)]
    [InlineData(-1, 5_000)]
    [InlineData(1, 0)]
    public void Request_rejects_non_positive_values(int requested, int batchSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BulkLoad.Request(1, requested, batchSize, RequestedAt));
    }
}
