using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Catalog.Application.Validation;

namespace Catalog.Application.Common;

/// <summary>Página y búsqueda por nombre de proveedores y clientes (R55F, R60F).</summary>
public sealed class NamedPageQuery
{
    public const int FirstPage = 1;

    public const int DefaultPageSize = 20;

    public const int SearchMaxLength = 40;

    [Range(FirstPage, int.MaxValue)]
    [DefaultValue(FirstPage)]
    public int Page { get; set; } = FirstPage;

    [Range(1, int.MaxValue)]
    [DefaultValue(DefaultPageSize)]
    public int PageSize { get; set; } = DefaultPageSize;

    [StringLength(SearchMaxLength)]
    [NoNullCharacter]
    public string? Search { get; set; }
}
