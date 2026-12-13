using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.Validation;

/// <summary>PostgreSQL no admite el carácter nulo en un texto: sin esta regla sería un 500 (R31NF).</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NoNullCharacterAttribute : ValidationAttribute
{
    public NoNullCharacterAttribute()
        : base("El campo {0} no admite el carácter nulo.")
    {
    }

    public override bool IsValid(object? value) =>
        value is not string text || !text.Contains('\0', StringComparison.Ordinal);
}
