namespace Catalog.Application.Categories;

public sealed class CategoryResponse
{
    public int CategoryId { get; init; }

    public string CategoryName { get; init; } = string.Empty;

    public string? Description { get; init; }

    public string? Picture { get; init; }
}
