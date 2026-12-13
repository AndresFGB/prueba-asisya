using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.BulkLoads;

/// <summary>Cuerpo de <c>POST /products/bulk-loads/generate</c> y <c>POST /orders/bulk-loads/generate</c> (R05F, R71F).</summary>
public sealed class GenerateBulkLoadRequest
{
    [Required]
    [Range(1, int.MaxValue)]
    public int? Count { get; set; }
}
