using System.ComponentModel.DataAnnotations;
using Catalog.Application.Validation;

namespace Catalog.Application.Categories;

/// <summary>Cuerpo de <c>POST /categories</c> (R02F).</summary>
public sealed class CreateCategoryRequest
{
    public const int NameMaxLength = 15;

    public const int PictureMaxLength = 500;

    [Required]
    [StringLength(NameMaxLength)]
    [NoNullCharacter]
    public string CategoryName { get; set; } = string.Empty;

    [NoNullCharacter]
    public string? Description { get; set; }

    [StringLength(PictureMaxLength)]
    [ImageUrl]
    public string? Picture { get; set; }
}
