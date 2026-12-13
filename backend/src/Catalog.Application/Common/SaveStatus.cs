namespace Catalog.Application.Common;

/// <summary>Resultado de guardar los cambios de un registro ya leído.</summary>
public enum SaveStatus
{
    Saved,
    NotFound,

    /// <summary>Cambió desde que se leyó (R39F).</summary>
    Stale,

    DuplicateName,
}
