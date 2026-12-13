using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.Categories;

/// <summary>Cuerpo de <c>PUT /categories/{id}</c> (R37F, R39F).</summary>
public sealed class UpdateCategoryRequest : CreateCategoryRequest
{
    /// <summary>La versión que se leyó. Es anulable para distinguir la omisión.</summary>
    [Required]
    public uint? Version { get; set; }
}
