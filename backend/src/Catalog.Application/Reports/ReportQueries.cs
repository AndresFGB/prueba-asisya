using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.Reports;

/// <summary>Rango de un reporte: días en UTC, ambos incluidos (R69F, R70F).</summary>
public class SalesPeriodQuery : IValidatableObject
{
    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
        {
            yield return new ValidationResult("La fecha inicial no puede ser posterior a la final.", [nameof(To)]);
        }
    }
}

/// <summary>Parámetros de <c>GET /reports/top-products</c> (R69F).</summary>
public sealed class TopProductsQuery : SalesPeriodQuery
{
    public const int DefaultTop = 10;

    /// <summary>Cantidad de productos; como máximo, el tamaño máximo de página.</summary>
    [Range(1, int.MaxValue)]
    [DefaultValue(DefaultTop)]
    public int Top { get; set; } = DefaultTop;

    public int? CategoryId { get; set; }

    public int? SupplierId { get; set; }
}
