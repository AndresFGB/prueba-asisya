namespace Catalog.Application.Options;

/// <summary>Generación masiva de productos (R35NF, S-09). Sección <c>BulkLoad</c>.</summary>
public class BulkLoadOptions
{
    public const string SectionName = "BulkLoad";

    public int MaxProducts { get; set; } = 100_000;

    public int BatchSize { get; set; } = 5_000;

    public int MaxErrors { get; set; } = 1_000;

    public int PollIntervalMilliseconds { get; set; } = 2_000;

    /// <summary>Sin renovar en este tiempo, otra réplica retoma la carga (R24NF).</summary>
    public int LeaseSeconds { get; set; } = 30;

    public string ReplicaName { get; set; } = string.Empty;

    /// <summary>Carpeta de los archivos importados; las réplicas deben compartirla (R34F, R24NF).</summary>
    public string ImportDirectory { get; set; } = "imports";
}
