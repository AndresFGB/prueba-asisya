namespace Catalog.Application.Categories;

public enum CategoryWriteStatus
{
    Saved,
    NotFound,
    DuplicateName,
    StaleVersion,
}

/// <summary>Resultado de actualizar; <see cref="Category"/> solo acompaña a <c>Saved</c>.</summary>
public sealed record CategoryWriteResult(CategoryWriteStatus Status, CategoryResponse? Category = null);
