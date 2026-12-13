using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

public static class BulkLoadMappings
{
    public static BulkLoadResponse ToResponse(
        this BulkLoad load,
        IReadOnlyList<BulkLoadError>? errors = null) =>
        new()
        {
            BulkLoadId = load.BulkLoadId,
            Status = load.Status.ToString(),
            Source = load.Source,
            Target = load.Target.ToString(),
            Requested = load.Requested,
            BatchSize = load.BatchSize,
            TotalBatches = load.TotalBatches,
            ConfirmedBatches = load.ConfirmedBatches,
            Inserted = load.Inserted,
            Failed = load.Failed,
            ProcessedBy = load.ProcessedBy,
            CancelRequested = load.CancelRequested,
            ResumeCount = load.ResumeCount,
            RequestedBy = load.RequestedBy,
            RequestedAt = load.RequestedAt,
            StartedAt = load.StartedAt,
            FinishedAt = load.FinishedAt,
            Errors =
            [
                .. (errors ?? []).Select(error => new BulkLoadErrorResponse(
                    error.Position,
                    error.BatchNumber,
                    error.Field,
                    error.Code,
                    error.Message)),
            ],
        };
}
