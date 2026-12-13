using System.ComponentModel.DataAnnotations;
using Catalog.Application.Validation;

namespace Catalog.Application.Products;

/// <summary>Cuerpo de <c>POST /products</c> y <c>PUT /products/{id}</c> (R04F, R12F, R57F).</summary>
public sealed class ProductRequest
{
    public const int NameMaxLength = 40;

    public const int QuantityPerUnitMaxLength = 20;

    /// <summary>Máximo que admite la columna <c>numeric(10,2)</c>.</summary>
    public const string MaxUnitPrice = "99999999.99";

    [Required]
    [StringLength(NameMaxLength)]
    [NoNullCharacter]
    public string ProductName { get; set; } = string.Empty;

    /// <summary>Obligatoria en la API (S-15). Es anulable para distinguir la omisión.</summary>
    [Required]
    public int? CategoryId { get; set; }

    /// <summary>Opcional; si llega, el proveedor debe existir (R57F).</summary>
    public int? SupplierId { get; set; }

    [StringLength(QuantityPerUnitMaxLength)]
    [NoNullCharacter]
    public string? QuantityPerUnit { get; set; }

    [Range(typeof(decimal), "0", MaxUnitPrice, ParseLimitsInInvariantCulture = true)]
    [TwoDecimals]
    public decimal? UnitPrice { get; set; }

    [Range(0, short.MaxValue)]
    public short? UnitsInStock { get; set; }

    [Range(0, short.MaxValue)]
    public short? UnitsOnOrder { get; set; }

    [Range(0, short.MaxValue)]
    public short? ReorderLevel { get; set; }

    public bool? Discontinued { get; set; }
}
