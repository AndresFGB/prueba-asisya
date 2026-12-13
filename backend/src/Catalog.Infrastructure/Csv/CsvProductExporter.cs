using System.Buffers;
using System.Globalization;
using System.Text;
using Catalog.Application.Products;
using Catalog.Domain.Entities;

namespace Catalog.Infrastructure.Csv;

/// <summary>
/// CSV en UTF-8 con las columnas que acepta la importación. En memoria solo está el búfer de
/// escritura (R27NF).
/// </summary>
public sealed class CsvProductExporter : IProductExporter
{
    private static readonly string Header = string.Join(
        ',',
        ProductCsv.ProductId,
        ProductCsv.ProductName,
        ProductCsv.CategoryId,
        ProductCsv.CategoryName,
        ProductCsv.SupplierId,
        ProductCsv.SupplierName,
        ProductCsv.QuantityPerUnit,
        ProductCsv.UnitPrice,
        ProductCsv.UnitsInStock,
        ProductCsv.UnitsOnOrder,
        ProductCsv.ReorderLevel,
        ProductCsv.Discontinued);

    private static readonly SearchValues<char> Quotable = SearchValues.Create(",\"\r\n");

    public async Task WriteAsync(
        Stream output,
        IAsyncEnumerable<Product> products,
        CancellationToken cancellationToken)
    {
        // Sin using: ante un fallo no se vacía el búfer, y si nada salió la API aún responde 503.
        // La marca de orden de bytes es para que las hojas de cálculo reconozcan las tildes.
        var writer = new StreamWriter(output, new UTF8Encoding(true), bufferSize: 32 * 1024, leaveOpen: true);
        var line = new StringBuilder(Header);
        await WriteLineAsync(writer, line, cancellationToken);

        await foreach (var product in products.WithCancellation(cancellationToken))
        {
            line.Clear()
                .Append(CultureInfo.InvariantCulture, $"{product.ProductId},")
                .Append(Text(product.ProductName)).Append(',')
                .Append(CultureInfo.InvariantCulture, $"{product.CategoryId},")
                .Append(Text(product.Category?.CategoryName)).Append(',')
                .Append(CultureInfo.InvariantCulture, $"{product.SupplierId},")
                .Append(Text(product.Supplier?.CompanyName)).Append(',')
                .Append(Text(product.QuantityPerUnit)).Append(',')
                .Append(CultureInfo.InvariantCulture, $"{product.UnitPrice},{product.UnitsInStock},")
                .Append(CultureInfo.InvariantCulture, $"{product.UnitsOnOrder},{product.ReorderLevel},")
                .Append(product.Discontinued is { } discontinued ? (discontinued ? "true" : "false") : string.Empty);
            await WriteLineAsync(writer, line, cancellationToken);
        }

        await writer.FlushAsync(cancellationToken);
    }

    private static async Task WriteLineAsync(StreamWriter writer, StringBuilder line, CancellationToken ct)
    {
        line.Append("\r\n");
        await writer.WriteAsync(line, ct);
    }

    private static string Text(string? value)
    {
        if (value is null)
        {
            return string.Empty;
        }

        var safe = ProductCsv.Protect(value);
        return safe.AsSpan().ContainsAny(Quotable) ? $"\"{safe.Replace("\"", "\"\"")}\"" : safe;
    }
}
