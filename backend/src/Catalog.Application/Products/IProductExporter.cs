using Catalog.Domain.Entities;

namespace Catalog.Application.Products;

/// <summary>Escribe los productos en un archivo a medida que llegan (R35F, R27NF).</summary>
public interface IProductExporter
{
    Task WriteAsync(Stream output, IAsyncEnumerable<Product> products, CancellationToken cancellationToken);
}
