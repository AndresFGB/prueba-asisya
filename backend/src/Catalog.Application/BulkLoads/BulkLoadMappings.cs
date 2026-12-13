using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

public static class BulkLoadMappings
{
    public static BulkLoadResponse ToResponse(this BulkLoad load) =>
        new()
        {
            BulkLoadId = load.BulkLoadId,
            Status = load.Status.ToString(),
            Source = load.Source,
            Requested = load.Requested,
            BatchSize = load.BatchSize,
            TotalBatches = load.TotalBatches,
            ConfirmedBatches = load.ConfirmedBatches,
            Inserted = load.Inserted,
            ProcessedBy = load.ProcessedBy,
            RequestedBy = load.RequestedBy,
            RequestedAt = load.RequestedAt,
            StartedAt = load.StartedAt,
            FinishedAt = load.FinishedAt,
        };
}
