using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.Products;

/// <summary>Cuerpo de <c>PUT /products/{id}</c> (R12F, R39F).</summary>
public sealed class UpdateProductRequest : ProductRequest
{
    /// <summary>La versión que se leyó. Es anulable para distinguir la omisión.</summary>
    [Required]
    public uint? Version { get; set; }
}
