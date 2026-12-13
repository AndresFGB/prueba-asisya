namespace Catalog.Domain.Entities;

/// <summary>
/// Estado de una carga masiva (R09I, R31F–R33F). Parcial: algún lote no se confirmó.
/// </summary>
public enum BulkLoadStatus
{
    Pendiente,
    EnProceso,
    Completada,
    Fallida,
    Parcial,
    Cancelada,
    Deshecha,
}
