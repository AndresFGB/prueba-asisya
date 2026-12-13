namespace Catalog.Application.BulkLoads;

/// <summary>Fuente que repite la misma secuencia para una semilla (R24NF).</summary>
public interface IRandomSourceFactory
{
    IRandomSource Create(int seed);
}
