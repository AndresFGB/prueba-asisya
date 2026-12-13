using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Catalog.Domain.Entities;

namespace Catalog.Application.Orders;

/// <summary>Parámetros de <c>GET /orders</c> (R65F). Las fechas son días en UTC, ambos incluidos.</summary>
public sealed class OrderListQuery : IValidatableObject
{
    [Range(1, int.MaxValue)]
    [DefaultValue(1)]
    public int Page { get; set; } = 1;

    [Range(1, int.MaxValue)]
    [DefaultValue(20)]
    public int PageSize { get; set; } = 20;

    public int? CustomerId { get; set; }

    public int? EmployeeId { get; set; }

    /// <summary>Pendiente, Despachada o Cancelada.</summary>
    public string? Status { get; set; }

    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    /// <summary>Por lista cerrada: el enum admitiría números fuera del contrato.</summary>
    public static bool TryParseStatus(string? value, out OrderStatus? status)
    {
        status = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        foreach (var candidate in Enum.GetValues<OrderStatus>())
        {
            if (string.Equals(value.Trim(), candidate.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                status = candidate;
                return true;
            }
        }

        return false;
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!TryParseStatus(Status, out _))
        {
            yield return new ValidationResult(
                "El estado debe ser 'Pendiente', 'Despachada' o 'Cancelada'.",
                [nameof(Status)]);
        }

        if (From > To)
        {
            yield return new ValidationResult("La fecha inicial no puede ser posterior a la final.", [nameof(To)]);
        }
    }
}
