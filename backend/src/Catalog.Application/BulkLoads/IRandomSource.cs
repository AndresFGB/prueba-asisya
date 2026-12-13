namespace Catalog.Application.BulkLoads;

/// <summary>Fuente de números aleatorios sustituible en las pruebas (R20NF, diseño D7).</summary>
public interface IRandomSource
{
    int Next(int minInclusive, int maxExclusive);
}
