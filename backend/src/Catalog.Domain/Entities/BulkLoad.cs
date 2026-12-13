namespace Catalog.Domain.Entities;

/// <summary>
/// Carga masiva de productos u órdenes (ED-05, R09I). Tabla BulkLoads; el proceso de fondo la toma
/// como cola y el escritor actualiza sus contadores por lote.
/// </summary>
public class BulkLoad
{
    public const string GeneratorSource = "Generador";
    public const string CsvSource = "CSV";
    public const int SourceMaxLength = 20;
    public const int FilePathMaxLength = 260;
    public const int ProcessedByMaxLength = 100;
    public const int SourceIpMaxLength = 45;

    public static readonly BulkLoadStatus[] Retryable = [BulkLoadStatus.Parcial, BulkLoadStatus.Fallida];

    public static readonly BulkLoadStatus[] Undoable =
        [BulkLoadStatus.Completada, BulkLoadStatus.Parcial, BulkLoadStatus.Fallida, BulkLoadStatus.Cancelada];

    public int BulkLoadId { get; set; }

    /// <summary>Usuario que solicitó la carga; llave foránea a Users.</summary>
    public int RequestedBy { get; set; }

    public DateTime RequestedAt { get; set; }

    /// <summary>Origen de la carga: <see cref="GeneratorSource"/> o <see cref="CsvSource"/>.</summary>
    public string Source { get; set; } = string.Empty;

    public BulkLoadTarget Target { get; set; }

    /// <summary>Archivo en el volumen local; solo en las importaciones (R34F).</summary>
    public string? FilePath { get; set; }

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

    /// <summary>IP desde la que se solicitó.</summary>
    public string? SourceIp { get; set; }

    /// <summary>Semilla del generador: un lote se regenera igual al reanudar (R24NF).</summary>
    public int? Seed { get; set; }

    /// <summary>Se pidió cancelar; la carga se detiene al terminar el lote en curso (R31F).</summary>
    public bool CancelRequested { get; set; }

    /// <summary>Hasta cuándo la réplica tiene asignada la carga (R24NF).</summary>
    public DateTime? LeaseUntil { get; set; }

    /// <summary>Veces que se reanudó tras una caída (R46NF).</summary>
    public int ResumeCount { get; set; }

    /// <summary>Números de los lotes confirmados, desde 1; los demás están pendientes (R25NF, R32F).</summary>
    public int[] DoneBatches { get; set; } = [];

    public IEnumerable<int> PendingBatches() => Enumerable.Range(1, TotalBatches).Except(DoneBatches);

    /// <summary>Posición absoluta del primer registro del lote, desde 1.</summary>
    public int FirstRowOf(int batchNumber) => (batchNumber - 1) * BatchSize + 1;

    public int SizeOf(int batchNumber) => Math.Min(BatchSize, Requested - FirstRowOf(batchNumber) + 1);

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
