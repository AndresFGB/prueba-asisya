namespace Catalog.Application.BulkLoads;

/// <summary>Resultado de solicitar una carga masiva (R05F, R06F).</summary>
public enum BulkLoadRequestStatus
{
    Accepted,
    CountAboveMaximum,
    MissingCategories,
}

public sealed record BulkLoadRequestResult(BulkLoadRequestStatus Status, BulkLoadResponse? Load = null);
