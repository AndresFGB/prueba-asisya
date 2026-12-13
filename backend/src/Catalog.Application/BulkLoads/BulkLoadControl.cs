using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.BulkLoads;

/// <summary>Parámetros de <c>GET /products/bulk-loads</c> (R29F).</summary>
public sealed class BulkLoadListQuery
{
    [Range(1, int.MaxValue)]
    [DefaultValue(1)]
    public int Page { get; set; } = 1;

    [Range(1, int.MaxValue)]
    [DefaultValue(20)]
    public int PageSize { get; set; } = 20;
}

public sealed class BulkLoadListResponse
{
    public IReadOnlyList<BulkLoadResponse> Items { get; init; } = [];

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }

    public int TotalPages { get; init; }

    /// <summary>Máximo configurado por carga, para validar antes de pedirla (R46F).</summary>
    public int MaxProducts { get; init; }
}

public enum BulkLoadActionStatus
{
    Done,
    NotFound,

    /// <summary>El estado de la carga no admite la acción.</summary>
    NotAllowed,
}

/// <summary>Resultado de cancelar o reintentar; <see cref="Load"/> solo acompaña a <c>Done</c>.</summary>
public sealed record BulkLoadActionResult(BulkLoadActionStatus Status, BulkLoadResponse? Load = null);

/// <summary>Productos de una carga deshecha: los eliminados y los que solo se descontinuaron (R73F).</summary>
public sealed record BulkLoadUndo(IReadOnlyList<int> Deleted, IReadOnlyList<int> Discontinued);

public sealed record BulkLoadUndoResponse(BulkLoadResponse Load, int Deleted, int Discontinued);

public sealed record BulkLoadUndoResult(BulkLoadActionStatus Status, BulkLoadUndoResponse? Response = null);
