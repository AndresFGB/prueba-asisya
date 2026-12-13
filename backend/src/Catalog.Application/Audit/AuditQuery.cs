using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.Audit;

/// <summary>Parámetros de <c>GET /audit</c> (R27F). Las fechas son días en UTC, ambos incluidos.</summary>
public sealed class AuditQuery : IValidatableObject
{
    [Range(1, int.MaxValue)]
    [DefaultValue(1)]
    public int Page { get; set; } = 1;

    [Range(1, int.MaxValue)]
    [DefaultValue(20)]
    public int PageSize { get; set; } = 20;

    public string? Action { get; set; }

    public string? EntityType { get; set; }

    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    /// <summary>Devuelve el valor de la lista que coincide sin distinguir mayúsculas, o null.</summary>
    public static string? Match(string[] values, string? value) =>
        values.FirstOrDefault(candidate => string.Equals(candidate, value?.Trim(), StringComparison.OrdinalIgnoreCase));

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Action) && Match(AuditActions.All, Action) is null)
        {
            yield return new ValidationResult("La acción no existe.", [nameof(Action)]);
        }

        if (!string.IsNullOrWhiteSpace(EntityType) && Match(AuditEntities.All, EntityType) is null)
        {
            yield return new ValidationResult("El tipo de entidad no existe.", [nameof(EntityType)]);
        }

        if (From > To)
        {
            yield return new ValidationResult("La fecha inicial no puede ser posterior a la final.", [nameof(To)]);
        }
    }
}
