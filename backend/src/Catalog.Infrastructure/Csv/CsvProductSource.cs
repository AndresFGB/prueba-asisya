using Catalog.Application.BulkLoads;
using Catalog.Application.Products;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Csv;

/// <summary>
/// Productos de un CSV, lote a lote (R34F, R27NF). La posición de cada uno es la línea del archivo
/// donde empieza (ED-06), que también evita duplicarlo al reintentar (R25NF).
/// </summary>
public sealed class CsvProductSource(CatalogDbContext context, ImportFileStore files) : IProductFileSource
{
    public const string InvalidRow = "FilaInvalida";
    public const string MissingFile = "ArchivoNoDisponible";

    public string Source => BulkLoad.CsvSource;

    public bool Accepts(string fileName) =>
        string.Equals(Path.GetExtension(fileName), ".csv", StringComparison.OrdinalIgnoreCase);

    public async Task<FileInspection> InspectAsync(string filePath, CancellationToken ct)
    {
        try
        {
            using var csv = new CsvReader(File.OpenRead(files.PathOf(filePath)));
            if (await csv.ReadAsync(ct) is not { } header)
            {
                return new(0, "El archivo está vacío.");
            }

            var columns = ProductCsv.Columns(header);
            var missing = ProductCsv.Required.Where(column => !columns.ContainsKey(column)).ToArray();
            if (missing.Length > 0)
            {
                return new(0, $"Faltan las columnas: {string.Join(", ", missing)}.");
            }

            var records = 0;
            while (await csv.ReadAsync(ct) is not null)
            {
                records++;
            }

            return new(records, records == 0 ? "El archivo no tiene filas de productos." : null);
        }
        catch (CsvFormatException exception)
        {
            return new(0, exception.Message);
        }
    }

    public IProductReader Open(BulkLoad load) => new Reader(this, load);

    private sealed class Reader(CsvProductSource source, BulkLoad load) : IProductReader
    {
        private CsvReader? _csv;
        private Dictionary<string, int> _columns = [];
        private int _columnCount;

        /// <summary>Número del siguiente registro de datos, desde 1.</summary>
        private int _next = 1;

        public async Task<ProductBatch> ReadAsync(int batchNumber, CancellationToken ct)
        {
            var csv = await OpenAsync(ct);
            var first = load.FirstRowOf(batchNumber);
            while (_next < first && await csv.ReadAsync(ct) is not null)
            {
                _next++;
            }

            var rows = new List<(int Line, ProductRequest Request)>(load.SizeOf(batchNumber));
            var rejected = new List<BulkLoadError>();
            while (_next < first + load.SizeOf(batchNumber) && await csv.ReadAsync(ct) is { } record)
            {
                _next++;
                var (request, field, message) = ProductCsv.Parse(record, _columns, _columnCount);
                if (message is null)
                {
                    rows.Add((record.Line, request));
                }
                else
                {
                    rejected.Add(Reject(record.Line, field, message));
                }
            }

            return new(await source.ToProductsAsync(load, rows, rejected, ct), rejected);
        }

        public ValueTask DisposeAsync()
        {
            _csv?.Dispose();
            return ValueTask.CompletedTask;
        }

        private async Task<CsvReader> OpenAsync(CancellationToken ct)
        {
            if (_csv is not null)
            {
                return _csv;
            }

            var path = source.PathOf(load);
            if (path is null || !File.Exists(path))
            {
                throw new ProductSourceException(MissingFile, "El archivo de la carga no está disponible.");
            }

            _csv = new CsvReader(File.OpenRead(path));
            var header = await _csv.ReadAsync(ct)
                ?? throw new ProductSourceException(MissingFile, "El archivo de la carga está vacío.");
            _columns = ProductCsv.Columns(header);
            _columnCount = header.Fields.Count;
            return _csv;
        }
    }

    private static BulkLoadError Reject(int line, string? field, string message) =>
        new() { Position = line, Field = field, Code = InvalidRow, Message = message };

    private string? PathOf(BulkLoad load) => load.FilePath is null ? null : files.PathOf(load.FilePath);

    /// <summary>La categoría y el proveedor deben existir; se consultan solo los del lote.</summary>
    private async Task<List<Product>> ToProductsAsync(
        BulkLoad load,
        List<(int Line, ProductRequest Request)> rows,
        List<BulkLoadError> rejected,
        CancellationToken ct)
    {
        var categoryIds = rows.Select(row => row.Request.CategoryId!.Value).Distinct().ToArray();
        var supplierIds = rows.Select(row => row.Request.SupplierId).OfType<int>().Distinct().ToArray();
        var categories = await context.Categories
            .Where(category => categoryIds.Contains(category.CategoryId))
            .Select(category => category.CategoryId)
            .ToHashSetAsync(ct);
        var suppliers = await context.Suppliers
            .Where(supplier => supplierIds.Contains(supplier.SupplierId))
            .Select(supplier => supplier.SupplierId)
            .ToHashSetAsync(ct);

        var products = new List<Product>(rows.Count);
        foreach (var (line, request) in rows)
        {
            if (!categories.Contains(request.CategoryId!.Value))
            {
                rejected.Add(Reject(line, ProductCsv.CategoryId, "La categoría indicada no existe."));
            }
            else if (request.SupplierId is { } supplier && !suppliers.Contains(supplier))
            {
                rejected.Add(Reject(line, ProductCsv.SupplierId, "El proveedor indicado no existe."));
            }
            else
            {
                var product = request.ToProduct();
                product.BulkLoadId = load.BulkLoadId;
                product.LoadPosition = line;
                products.Add(product);
            }
        }

        return products;
    }
}
