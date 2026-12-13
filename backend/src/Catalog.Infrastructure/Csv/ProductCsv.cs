using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Catalog.Application.Products;

namespace Catalog.Infrastructure.Csv;

/// <summary>Columnas del archivo de productos, comunes a la importación y la exportación (R34F, R35F).</summary>
public static class ProductCsv
{
    public const string ProductId = "ProductId";
    public const string ProductName = "ProductName";
    public const string CategoryId = "CategoryId";
    public const string CategoryName = "CategoryName";
    public const string SupplierId = "SupplierId";
    public const string SupplierName = "SupplierName";
    public const string QuantityPerUnit = "QuantityPerUnit";
    public const string UnitPrice = "UnitPrice";
    public const string UnitsInStock = "UnitsInStock";
    public const string UnitsOnOrder = "UnitsOnOrder";
    public const string ReorderLevel = "ReorderLevel";
    public const string Discontinued = "Discontinued";

    public static readonly string[] Required = [ProductName, CategoryId];

    /// <summary>Una hoja de cálculo ejecuta como fórmula un texto que empiece así (OWASP, CSV injection).</summary>
    private const string FormulaStart = "=+-@\t\r";

    public static string Protect(string value) => IsFormula(value, 0) ? $"'{value}" : value;

    public static string Restore(string value) => value.StartsWith('\'') && IsFormula(value, 1) ? value[1..] : value;

    /// <summary>Posición de cada columna del encabezado, sin distinguir mayúsculas.</summary>
    public static Dictionary<string, int> Columns(CsvRecord header)
    {
        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < header.Fields.Count; index++)
        {
            columns.TryAdd(header.Fields[index].Trim(), index);
        }

        return columns;
    }

    /// <summary>La fila con las mismas reglas que <c>POST /products</c>; si no las cumple, el primer error.</summary>
    public static (ProductRequest Request, string? Field, string? Message) Parse(
        CsvRecord record,
        IReadOnlyDictionary<string, int> columns,
        int columnCount)
    {
        var request = new ProductRequest();
        if (record.Fields.Count != columnCount)
        {
            return (request, null, $"La fila tiene {record.Fields.Count} columnas y el encabezado {columnCount}.");
        }

        string? failedField = null;
        request.ProductName = Restore(Text(ProductName) ?? string.Empty);
        request.QuantityPerUnit = Text(QuantityPerUnit) is { } quantity ? Restore(quantity) : null;
        request.CategoryId = Value<int>(CategoryId, int.TryParse);
        request.SupplierId = Value<int>(SupplierId, int.TryParse);
        request.UnitPrice = Value<decimal>(UnitPrice, TryParsePrice);
        request.UnitsInStock = Value<short>(UnitsInStock, short.TryParse);
        request.UnitsOnOrder = Value<short>(UnitsOnOrder, short.TryParse);
        request.ReorderLevel = Value<short>(ReorderLevel, short.TryParse);
        request.Discontinued = Value<bool>(Discontinued, TryParseBool);

        if (failedField is not null)
        {
            return (request, failedField, "El valor no tiene el formato esperado.");
        }

        var results = new List<ValidationResult>();
        return Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true)
            ? (request, null, null)
            : (request, results[0].MemberNames.FirstOrDefault(), results[0].ErrorMessage);

        string? Text(string column) =>
            columns.TryGetValue(column, out var index) && !string.IsNullOrWhiteSpace(record.Fields[index])
                ? record.Fields[index]
                : null;

        T? Value<T>(string column, TryParser<T> parse)
            where T : struct
        {
            if (Text(column) is not { } text)
            {
                return null;
            }

            if (parse(text.Trim(), out var value))
            {
                return value;
            }

            failedField ??= column;
            return null;
        }
    }

    private delegate bool TryParser<T>(string text, out T value);

    /// <summary>Punto decimal y sin separador de miles: «1,5» no es quince.</summary>
    private static bool TryParsePrice(string text, out decimal value) =>
        decimal.TryParse(
            text,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out value);

    private static bool TryParseBool(string text, out bool value) => bool.TryParse(text, out value);

    /// <summary>Los apóstrofos previos no cuentan: así quitar uno siempre devuelve el texto original.</summary>
    private static bool IsFormula(string value, int from)
    {
        while (from < value.Length && value[from] == '\'')
        {
            from++;
        }

        return from < value.Length && FormulaStart.Contains(value[from]);
    }
}
