namespace Catalog.Domain.Entities;

/// <summary>
/// Carga masiva de productos u órdenes (ED-05, R09I). Tabla BulkLoads; el proceso de fondo la toma
/// como cola y el escritor actualiza sus contadores por lote.
/// </summary>
public class BulkLoad
{
    public const string GeneratorSource = "Generador";
    public const int SourceMaxLength = 20;
    public const int ProcessedByMaxLength = 100;

    public int BulkLoadId { get; set; }

    /// <summary>Usuario que solicitó la carga; llave foránea a Users.</summary>
    public int RequestedBy { get; set; }

    public DateTime RequestedAt { get; set; }

    /// <summary>Origen de la carga; en la entrega 1, <see cref="GeneratorSource"/>.</summary>
    public string Source { get; set; } = string.Empty;

    public BulkLoadTarget Target { get; set; }

    /// <summary>Cantidad de registros solicitada; mayor que cero.</summary>
    public int Requested { get; set; }

    /// <summary>Tamaño de cada lote; mayor que cero.</summary>
    public int BatchSize { get; set; }

    public int TotalBatches { get; set; }

    public int ConfirmedBatches { get; set; }

    public int Inserted { get; set; }

    /// <summary>Registros que no se pudieron crear.</summary>
    public int Failed { get; set; }

    public BulkLoadStatus Status { get; set; }

    /// <summary>Réplica que tomó la carga; vacío mientras está Pendiente.</summary>
    public string? ProcessedBy { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? FinishedAt { get; set; }

    /// <summary>Registra una carga nueva en estado Pendiente con origen Generador (R05F, D3).</summary>
    public static BulkLoad Request(int requestedBy, int requested, int batchSize, DateTime requestedAtUtc,
        BulkLoadTarget target = BulkLoadTarget.Productos)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requested);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        return new BulkLoad
        {
            RequestedBy = requestedBy,
            RequestedAt = requestedAtUtc,
            Source = GeneratorSource,
            Target = target,
            Requested = requested,
            BatchSize = batchSize,
            TotalBatches = (requested + batchSize - 1) / batchSize,
            ConfirmedBatches = 0,
            Inserted = 0,
            Status = BulkLoadStatus.Pendiente,
        };
    }
}
