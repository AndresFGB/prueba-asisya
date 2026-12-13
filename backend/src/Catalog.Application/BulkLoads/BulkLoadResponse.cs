namespace Catalog.Application.BulkLoads;

/// <summary>Respuesta de los dos endpoints de cargas masivas (R05F, R28F, diseño D1).</summary>
public sealed class BulkLoadResponse
{
    public int BulkLoadId { get; init; }

    public string Status { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public int Requested { get; init; }

    public int BatchSize { get; init; }

    public int TotalBatches { get; init; }

    public int ConfirmedBatches { get; init; }

    public int Inserted { get; init; }

    public int Failed { get; init; }

    public string? ProcessedBy { get; init; }

    public bool CancelRequested { get; init; }

    /// <summary>Veces que se retomó tras una caída (R46NF).</summary>
    public int ResumeCount { get; init; }

    public int RequestedBy { get; init; }

    public DateTime RequestedAt { get; init; }

    public DateTime? StartedAt { get; init; }

    public DateTime? FinishedAt { get; init; }

    /// <summary>Como máximo el tope configurado; <see cref="Failed"/> cuenta todos.</summary>
    public IReadOnlyList<BulkLoadErrorResponse> Errors { get; init; } = [];
}

public sealed record BulkLoadErrorResponse(
    int Position,
    int BatchNumber,
    string? Field,
    string Code,
    string Message);
