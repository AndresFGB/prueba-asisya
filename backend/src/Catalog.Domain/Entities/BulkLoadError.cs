namespace Catalog.Domain.Entities;

/// <summary>Registro que falló dentro de una carga (ED-06, R10I).</summary>
public class BulkLoadError
{
    public const int FieldMaxLength = 40;
    public const int CodeMaxLength = 40;
    public const int MessageMaxLength = 200;

    public long ErrorId { get; set; }

    public int BulkLoadId { get; set; }

    /// <summary>Posición absoluta del registro en la carga, desde 1.</summary>
    public int Position { get; set; }

    /// <summary>Lote del registro, desde 1.</summary>
    public int BatchNumber { get; set; }

    /// <summary>Vacío si el error es del lote completo.</summary>
    public string? Field { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
