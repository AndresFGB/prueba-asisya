namespace Catalog.Application.Products;

/// <summary>Descarga de todos los productos que cumplen los criterios del listado (R35F).</summary>
public sealed class ProductExportService(IProductRepository products, IProductExporter exporter)
{
    /// <summary>La paginación de la consulta no se usa: salen todos.</summary>
    public Task WriteAsync(ProductListQuery query, Stream output, CancellationToken cancellationToken) =>
        exporter.WriteAsync(
            output,
            products.StreamAsync(query.ToFilter(0, int.MaxValue), cancellationToken),
            cancellationToken);
}
