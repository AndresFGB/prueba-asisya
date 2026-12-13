using System.Globalization;
using Catalog.Application.Audit;
using Catalog.Application.Caching;

namespace Catalog.Application.Categories;

/// <summary>Creación y consulta de categorías (R02F, R03F, R36NF).</summary>
public sealed class CategoryService(ICategoryRepository categories, ICatalogCache cache, IAuditTrail audit)
{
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
                    draft.Failure = "Ya existe una categoría con ese nombre.";
                    return null;
                }

                var response = category.ToResponse();
                draft.EntityId = category.CategoryId.ToString(CultureInfo.InvariantCulture);
                draft.NewValues = response;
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
    public async Task<IReadOnlyList<CategoryResponse>> ListAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGet<IReadOnlyList<CategoryResponse>>(CatalogCacheKeys.Categories, out var cached))
        {
            return cached;
        }

        var found = await categories.ListAsync(cancellationToken);
        IReadOnlyList<CategoryResponse> responses = [.. found.Select(category => category.ToResponse())];
        cache.Set(CatalogCacheKeys.Categories, responses);

        return responses;
    }
}
