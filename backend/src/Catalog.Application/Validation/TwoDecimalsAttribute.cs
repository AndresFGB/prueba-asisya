using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.Validation;

/// <summary>El precio tiene dos decimales (ED-01): más se rechazan en lugar de redondear en silencio.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class TwoDecimalsAttribute : ValidationAttribute
{
    public TwoDecimalsAttribute()
        : base("El campo {0} admite como máximo dos decimales.")
    {
    }

    public override bool IsValid(object? value) =>
        value is not decimal number || decimal.Round(number, 2) == number;
}
