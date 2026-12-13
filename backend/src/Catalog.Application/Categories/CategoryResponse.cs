namespace Catalog.Application.Categories;

public sealed class CategoryResponse
{
    public int CategoryId { get; init; }

    public string CategoryName { get; init; } = string.Empty;

    public string? Description { get; init; }

    public string? Picture { get; init; }

    /// <summary>Se devuelve al actualizar (R39F).</summary>
    public uint Version { get; init; }
}
