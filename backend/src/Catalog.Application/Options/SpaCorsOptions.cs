namespace Catalog.Application.Options;

/// <summary>Origen de la SPA autorizado por CORS (R37NF). Sección <c>Cors</c>.</summary>
public class SpaCorsOptions
{
    public const string SectionName = "Cors";

    /// <summary>Vacío: ningún origen externo autorizado.</summary>
    public string SpaOrigin { get; set; } = string.Empty;
}
