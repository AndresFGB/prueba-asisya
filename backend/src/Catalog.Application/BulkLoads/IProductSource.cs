using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>
/// De dónde salen los productos de una carga (R34NF). Un formato nuevo solo agrega un adaptador:
/// el proceso de carga elige la fuente por <see cref="BulkLoad.Source"/>.
/// </summary>
public interface IProductSource
{
    /// <summary>Valor de <see cref="BulkLoad.Source"/> que atiende.</summary>
    string Source { get; }

    /// <summary>No falla: los problemas de la fuente se informan al leer el lote.</summary>
    IProductReader Open(BulkLoad load);
}

public interface IProductReader : IAsyncDisposable
{
    /// <summary>Los lotes se piden en orden creciente; los ya confirmados se saltan (R24NF).</summary>
    Task<ProductBatch> ReadAsync(int batchNumber, CancellationToken ct);
}

/// <summary>
/// Productos de un lote, con <see cref="Product.BulkLoadId"/> y <see cref="Product.LoadPosition"/>,
/// y los registros que la fuente rechazó (R30F).
/// </summary>
public sealed record ProductBatch(IReadOnlyList<Product> Products, IReadOnlyList<BulkLoadError> Rejected);

/// <summary>La fuente no puede entregar el lote; el código queda en los errores de la carga.</summary>
public sealed class ProductSourceException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
