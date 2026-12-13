namespace Catalog.Domain.Entities;

/// <summary>
/// Estado de una carga masiva (R09I, S-18). En la entrega 1 no existe el estado Parcial:
/// una carga con lotes confirmados que falla queda Fallida.
/// </summary>
public enum BulkLoadStatus
{
    Pendiente,
    EnProceso,
    Completada,
    Fallida,
}
