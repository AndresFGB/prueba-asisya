using System.Globalization;
using Catalog.Application.Audit;
using Catalog.Application.Caching;
using Catalog.Application.Common;

namespace Catalog.Application.Categories;

/// <summary>Creación, consulta, edición y eliminación de categorías (R02F, R03F, R37F, R38F, R36NF).</summary>
public sealed class CategoryService(ICategoryRepository categories, ICatalogCache cache, IAuditTrail audit)
{
    private const string DuplicateName = "Ya existe una categoría con ese nombre.";
    private const string CategoryMissing = "La categoría no existe.";
    private const string StaleCategory = "La categoría cambió desde que se leyó.";

    /// <summary>Devuelve la categoría creada, o null si el nombre ya existe.</summary>
    public async Task<CategoryResponse?> CreateAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var draft = new AuditDraft(AuditActions.Create, AuditEntities.Category);

        var created = await audit.RunAsync(
            draft,
            async ct =>
            {
                var category = request.ToCategory();
                if (!await categories.TryAddAsync(category, ct))
                {
                    draft.Failure = DuplicateName;
                    return null;
                }

                var response = category.ToResponse();
                draft.EntityId = category.CategoryId.ToString(CultureInfo.InvariantCulture);
                draft.NewValues = CategorySnapshot.Of(category);
                return response;
            },
            cancellationToken);

        if (created is not null)
        {
            cache.Remove(CatalogCacheKeys.Categories);
        }

        return created;
    }

    /// <summary>Listado desde la caché o, si falta, desde la base (R36NF, diseño D5).</summary>
    public async Task<IReadOnlyList<CategoryResponse>> ListAsync(bool fresh, CancellationToken cancellationToken)
    {
        if (!fresh && cache.TryGet<IReadOnlyList<CategoryResponse>>(CatalogCacheKeys.Categories, out var cached))
        {
            return cached;
        }

        var found = await categories.ListAsync(cancellationToken);
        IReadOnlyList<CategoryResponse> responses = [.. found.Select(category => category.ToResponse())];
        cache.Set(CatalogCacheKeys.Categories, responses);

        return responses;
    }

    public async Task<CategoryWriteResult> UpdateAsync(
        int categoryId,
        UpdateCategoryRequest request,
        string? reason,
        CancellationToken cancellationToken)
    {
        var draft = new AuditDraft(AuditActions.Update, AuditEntities.Category)
        {
            EntityId = Id(categoryId),
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
        };

        var result = await audit.RunAsync(
            draft,
            async ct =>
            {
                var category = await categories.FindForUpdateAsync(categoryId, ct);
                if (category is null)
                {
                    draft.Failure = CategoryMissing;
                    return new CategoryWriteResult(CategoryWriteStatus.NotFound);
                }

                draft.OldValues = CategorySnapshot.Of(category);

                if (category.Version != request.Version)
                {
                    draft.Failure = StaleCategory;
                    return new(CategoryWriteStatus.StaleVersion);
                }

                request.ApplyTo(category);

                switch (await categories.TrySaveAsync(category, ct))
                {
                    case SaveStatus.NotFound:
                        draft.Failure = CategoryMissing;
                        return new(CategoryWriteStatus.NotFound);
                    case SaveStatus.Stale:
                        draft.Failure = StaleCategory;
                        return new(CategoryWriteStatus.StaleVersion);
                    case SaveStatus.DuplicateName:
                        draft.Failure = DuplicateName;
                        return new(CategoryWriteStatus.DuplicateName);
                }

                draft.NewValues = CategorySnapshot.Of(category);

                return new(CategoryWriteStatus.Saved, category.ToResponse());
            },
            cancellationToken);

        if (result.Status == CategoryWriteStatus.Saved)
        {
            cache.Remove(CatalogCacheKeys.Categories);
        }

        return result;
    }

    public async Task<CategoryDeleteStatus> DeleteAsync(
        int categoryId,
        string reason,
        CancellationToken cancellationToken)
    {
        var draft = new AuditDraft(AuditActions.Delete, AuditEntities.Category)
        {
            EntityId = Id(categoryId),
            Reason = reason.Trim(),
        };

        var status = await audit.RunAsync(
            draft,
            async ct =>
            {
                var existing = await categories.FindByIdAsync(categoryId, ct);
                draft.OldValues = existing is null ? null : CategorySnapshot.Of(existing);

                var deleted = await categories.DeleteAsync(categoryId, ct);
                draft.Failure = deleted switch
                {
                    CategoryDeleteStatus.NotFound => CategoryMissing,
                    CategoryDeleteStatus.HasProducts => "La categoría tiene productos.",
                    _ => null,
                };

                return deleted;
            },
            cancellationToken);

        if (status == CategoryDeleteStatus.Deleted)
        {
            cache.Remove(CatalogCacheKeys.Categories);
        }

        return status;
    }

    private static string Id(int categoryId) => categoryId.ToString(CultureInfo.InvariantCulture);
}
