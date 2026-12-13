using System.ComponentModel.DataAnnotations;
using Catalog.Application.Validation;

namespace Catalog.Application.Suppliers;

/// <summary>Cuerpo de <c>POST</c> y <c>PUT /suppliers</c> (R54F–R56F).</summary>
public sealed class SupplierRequest
{
    [Required]
    [StringLength(40)]
    [NoNullCharacter]
    public string CompanyName { get; set; } = string.Empty;

    [StringLength(30)]
    [NoNullCharacter]
    public string? ContactName { get; set; }

    [StringLength(30)]
    [NoNullCharacter]
    public string? ContactTitle { get; set; }

    [StringLength(60)]
    [NoNullCharacter]
    public string? Address { get; set; }

    [StringLength(15)]
    [NoNullCharacter]
    public string? City { get; set; }

    [StringLength(15)]
    [NoNullCharacter]
    public string? Region { get; set; }

    [StringLength(10)]
    [NoNullCharacter]
    public string? PostalCode { get; set; }

    [StringLength(15)]
    [NoNullCharacter]
    public string? Country { get; set; }

    [StringLength(24)]
    [NoNullCharacter]
    public string? Phone { get; set; }

    [StringLength(24)]
    [NoNullCharacter]
    public string? Fax { get; set; }

    [NoNullCharacter]
    public string? HomePage { get; set; }
}
