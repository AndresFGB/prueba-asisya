using System.ComponentModel.DataAnnotations;
using Catalog.Application.Validation;

namespace Catalog.Application.Orders;

/// <summary>Cuerpo de <c>POST /orders</c> (R64F). Cliente y vendedor son obligatorios (S-23).</summary>
public sealed class CreateOrderRequest : IValidatableObject
{
    public const string MaxMoney = "99999999.99";

    [Required]
    public int? CustomerId { get; set; }

    [Required]
    public int? EmployeeId { get; set; }

    public DateTimeOffset? RequiredDate { get; set; }

    [Range(typeof(decimal), "0", MaxMoney, ParseLimitsInInvariantCulture = true)]
    [TwoDecimals]
    public decimal? Freight { get; set; }

    [StringLength(40)]
    [NoNullCharacter]
    public string? ShipName { get; set; }

    [StringLength(60)]
    [NoNullCharacter]
    public string? ShipAddress { get; set; }

    [StringLength(15)]
    [NoNullCharacter]
    public string? ShipCity { get; set; }

    [StringLength(15)]
    [NoNullCharacter]
    public string? ShipRegion { get; set; }

    [StringLength(10)]
    [NoNullCharacter]
    public string? ShipPostalCode { get; set; }

    [StringLength(15)]
    [NoNullCharacter]
    public string? ShipCountry { get; set; }

    [Required]
    [MinLength(1)]
    public List<OrderLineRequest> Lines { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Lines.Any(line => line is null))
        {
            yield return new ValidationResult("Las líneas no admiten elementos vacíos.", [nameof(Lines)]);
        }
        else if (Lines.DistinctBy(line => line.ProductId).Count() != Lines.Count)
        {
            yield return new ValidationResult("Cada producto puede aparecer en una sola línea.", [nameof(Lines)]);
        }
    }
}

public sealed class OrderLineRequest
{
    [Required]
    public int? ProductId { get; set; }

    [Required]
    [Range(1, short.MaxValue)]
    public short? Quantity { get; set; }

    /// <summary>Entre 0 y 1; sin valor, 0.</summary>
    [Range(typeof(decimal), "0", "1", ParseLimitsInInvariantCulture = true)]
    [TwoDecimals]
    public decimal? Discount { get; set; }
}
