using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>Genera los productos aleatorios de un lote (R05I, R06F).</summary>
public interface IProductGenerator
{
    IReadOnlyList<Product> Generate(
        int count,
        int bulkLoadId,
        BulkLoadCategories categories,
        IRandomSource random);
}
