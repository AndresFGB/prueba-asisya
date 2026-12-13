using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.Orders;

/// <summary>Cuerpo de <c>POST /orders/{id}/ship</c> (R67F).</summary>
public sealed class ShipOrderRequest
{
    [Required]
    public int? ShipperId { get; set; }
}
