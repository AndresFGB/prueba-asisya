using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Catalog.Application.Validation;

namespace Catalog.Application.Products;

/// <summary>
/// Parámetros de consulta de <c>GET /products</c> (SRS 0.6; R07F–R10F, R36F). Lo fijo se valida
/// con DataAnnotations; el máximo de página depende de la configuración y lo comprueba el servicio.
/// </summary>
public sealed class ProductListQuery : IValidatableObject
{
    public const int FirstPage = 1;

    public const int DefaultPageSize = 20;

    public const int SearchMaxLength = 40;

    /// <summary>Máximo de <see cref="decimal"/>: el filtro no acota el precio por arriba.</summary>
    private const string MaxPriceLimit = "79228162514264337593543950335";

    [Range(FirstPage, int.MaxValue)]
    [DefaultValue(FirstPage)]
    public int Page { get; set; } = FirstPage;

    [Range(1, int.MaxValue)]
    [DefaultValue(DefaultPageSize)]
    public int PageSize { get; set; } = DefaultPageSize;

    /// <summary>Sin filtro por defecto; una categoría inexistente devuelve lista vacía (R08F).</summary>
    public int? CategoryId { get; set; }

    /// <summary>Sin filtro por defecto; un proveedor inexistente devuelve lista vacía (R58F).</summary>
    public int? SupplierId { get; set; }

    [Range(typeof(decimal), "0", MaxPriceLimit, ParseLimitsInInvariantCulture = true)]
    public decimal? MinPrice { get; set; }

    [Range(typeof(decimal), "0", MaxPriceLimit, ParseLimitsInInvariantCulture = true)]
    public decimal? MaxPrice { get; set; }

    [StringLength(SearchMaxLength)]
    [NoNullCharacter]
    public string? Search { get; set; }

    /// <summary>Lista cerrada <c>name</c>/<c>price</c>; sin valor, el listado sigue el identificador.</summary>
    public string? SortBy { get; set; }

    [DefaultValue("asc")]
    public string? SortDirection { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinPrice > MaxPrice)
        {
            yield return new ValidationResult(
                "El precio mínimo no puede ser mayor que el máximo.",
                [nameof(MaxPrice)]);
        }

        if (!ProductSorting.TryParseField(SortBy, out _))
        {
            yield return new ValidationResult(
                "El orden debe ser 'name' o 'price'.",
                [nameof(SortBy)]);
        }

        if (!ProductSorting.TryParseDirection(SortDirection, out _))
        {
            yield return new ValidationResult(
                "El sentido del orden debe ser 'asc' o 'desc'.",
                [nameof(SortDirection)]);
        }
    }
}
