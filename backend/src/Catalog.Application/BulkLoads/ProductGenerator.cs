using System.Globalization;
using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>
/// Genera los productos aleatorios de una carga (R05I, R06F, diseño D7). El orden de las
/// llamadas a <see cref="IRandomSource"/> es parte del contrato de las pruebas.
/// </summary>
public sealed class ProductGenerator : IProductGenerator
{
    /// <summary>Plantilla de nombre y valores posibles de cada grupo, en orden.</summary>
    public sealed record NameTemplate(string Format, string[][] Options)
    {
        /// <summary>Todas las combinaciones de la plantilla, formateadas.</summary>
        public IEnumerable<string> AllNames() =>
            Options.Aggregate(
                    new[] { Array.Empty<string>() },
                    (names, group) => names
                        .SelectMany(prefix => group.Select(value => prefix.Append(value).ToArray()))
                        .ToArray())
                .Select(values => string.Format(CultureInfo.InvariantCulture, Format, values));
    }

    public static readonly NameTemplate[] ServerTemplates =
    [
        new("Servidor rack {0} {1} GB", [["1U", "2U", "4U"], ["32", "64", "128", "256"]]),
        new("Servidor torre {0} núcleos {1} GB", [["8", "16", "32"], ["64", "128"]]),
        new("Switch {0} puertos {1} GbE", [["24", "48"], ["1", "10"]]),
        new("Almacenamiento NAS {0} TB", [["4", "8", "16", "32"]]),
    ];

    public static readonly NameTemplate[] CloudTemplates =
    [
        new("Máquina virtual {0} vCPU {1} GB", [["2", "4", "8", "16"], ["4", "8", "16", "32"]]),
        new("Almacenamiento en la nube {0} GB", [["100", "500", "1000"]]),
        new("Base de datos administrada {0}", [["S", "M", "L"]]),
        new("Respaldo en la nube {0} GB", [["100", "500", "1000"]]),
    ];

    public IReadOnlyList<Product> Generate(
        int count,
        int bulkLoadId,
        BulkLoadCategories categories,
        IRandomSource random)
    {
        var products = new List<Product>(count);
        for (var i = 0; i < count; i++)
        {
            var cloud = random.Next(0, 2) == 1;
            var templates = cloud ? CloudTemplates : ServerTemplates;
            var template = templates[random.Next(0, templates.Length)];

            var values = new string[template.Options.Length];
            for (var group = 0; group < template.Options.Length; group++)
            {
                values[group] = template.Options[group][random.Next(0, template.Options[group].Length)];
            }

            products.Add(new Product
            {
                ProductName = string.Format(CultureInfo.InvariantCulture, template.Format, values),
                CategoryId = cloud ? categories.CloudId : categories.ServersId,
                QuantityPerUnit = cloud ? "1 mes" : "1 unidad",
                // Pesos colombianos, sin centavos. El tope de la columna es 99.999.999,99.
                UnitPrice = random.Next(100_000, 100_000_000),
                UnitsInStock = (short)random.Next(0, 1001),
                UnitsOnOrder = (short)random.Next(0, 101),
                ReorderLevel = (short)random.Next(0, 51),
                Discontinued = random.Next(0, 20) == 0,
                BulkLoadId = bulkLoadId,
                SupplierId = null,
            });
        }

        return products;
    }
}
