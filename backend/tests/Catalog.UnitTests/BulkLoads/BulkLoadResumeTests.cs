using Catalog.Application.BulkLoads;
using Catalog.Domain.Entities;

namespace Catalog.UnitTests.BulkLoads;

/// <summary>Lotes pendientes y constancia de la reanudación (R24NF, R46NF).</summary>
public class BulkLoadResumeTests
{
    private static readonly DateTime Now = new(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void The_event_names_the_interrupted_batch_and_its_rows()
    {
        var load = new BulkLoad
        {
            BulkLoadId = 8,
            Requested = 100_000,
            BatchSize = 5_000,
            TotalBatches = 20,
            DoneBatches = [1, 2, 3, 4],
            ResumeCount = 1,
        };

        var log = BulkLoadResume.ToAuditLog(load, "api-2", Now);

        Assert.Equal(("Reanudar", "Carga", "8", "api-2"), (log.Action, log.EntityType, log.EntityId, log.Instance));
        Assert.Contains("lote 5, filas 20.001 a 25.000", log.NewValues, StringComparison.Ordinal);
    }

    [Fact]
    public void Batches_know_their_rows_and_the_last_one_is_shorter()
    {
        var load = new BulkLoad { Requested = 12_000, BatchSize = 5_000, TotalBatches = 3, DoneBatches = [2] };

        Assert.Equal([1, 3], load.PendingBatches());
        Assert.Equal((10_001, 2_000), (load.FirstRowOf(3), load.SizeOf(3)));
    }
}
