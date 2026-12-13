using Catalog.Domain.Entities;

namespace Catalog.Application.Categories;

/// <summary>Los datos editables de una categoría en un momento, para la auditoría (R24F).</summary>
public sealed record CategorySnapshot(string CategoryName, string? Description, string? Picture)
{
    public static CategorySnapshot Of(Category category) =>
        new(category.CategoryName, category.Description, category.Picture);
}
