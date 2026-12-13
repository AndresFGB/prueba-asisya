using System.Globalization;
using Catalog.Application.Audit;
using Catalog.Application.Caching;
using Catalog.Application.Categories;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Catalog.Application.BulkLoads;

/// <summary>Registro, consulta y control de cargas masivas (R05F, R06F, R28F–R34F).</summary>
public sealed class BulkLoadService(
    IBulkLoadRepository loads,
    ICategoryRepository categories,
    IOrderBulkLoadStore orderStore,
    IOptions<BulkLoadOptions> options,
    TimeProvider clock,
    IAuditTrail audit,
    IAuditContext context,
    IRandomSource random,
    IOptions<PaginationOptions> pagination,
    ICatalogCache cache,
    IEnumerable<IProductFileSource> fileSources,
    IImportFileStore files)
{
    public Task<BulkLoadRequestResult> RequestAsync(
        GenerateBulkLoadRequest request,
        int requestedBy,
        CancellationToken ct) =>
        AuditedAsync(
            request,
            requestedBy,
            BulkLoadTarget.Productos,
            async token =>
                await categories.FindByNameAsync(BulkLoadCategories.ServersName, token) is null
                || await categories.FindByNameAsync(BulkLoadCategories.CloudName, token) is null
                    ? BulkLoadRequestStatus.MissingCategories
                    : BulkLoadRequestStatus.Accepted,
            ct);

    /// <summary>Registra una generación de órdenes (R71F).</summary>
    public Task<BulkLoadRequestResult> RequestOrdersAsync(
        GenerateBulkLoadRequest request,
        int requestedBy,
        CancellationToken ct) =>
        AuditedAsync(
            request,
            requestedBy,
            BulkLoadTarget.Ordenes,
            async token => await orderStore.HasSeedDataAsync(token)
                ? BulkLoadRequestStatus.Accepted
                : BulkLoadRequestStatus.MissingSalesData,
            ct);

    /// <summary>
    /// Guarda el archivo y registra su importación en la misma cola que la generación (R34F). Si no
    /// se acepta, el archivo no queda.
    /// </summary>
    public async Task<BulkLoadRequestResult> ImportAsync(
        Stream content,
        string fileName,
        int requestedBy,
        CancellationToken ct)
    {
        var source = fileSources.FirstOrDefault(candidate => candidate.Accepts(fileName));
        var path = source is null ? null : await files.SaveAsync(content, ct);
        var accepted = false;
        try
        {
            var file = source is null
                ? new FileInspection(0, "El formato del archivo no se admite; debe ser .csv.")
                : await source.InspectAsync(path!, ct);
            var draft = new AuditDraft(AuditActions.Import, AuditEntities.BulkLoad);

            var result = await audit.RunAsync(
                draft,
                async token =>
                {
                    var status = file.Problem is not null ? BulkLoadRequestStatus.InvalidFile
                        : file.Records > options.Value.MaxProducts ? BulkLoadRequestStatus.CountAboveMaximum
                        : BulkLoadRequestStatus.Accepted;
                    if (status != BulkLoadRequestStatus.Accepted)
                    {
                        draft.Failure = file.Problem ?? "La cantidad supera el máximo configurado.";
                        return new BulkLoadRequestResult(status, Problem: draft.Failure);
                    }

                    var load = BulkLoad.Request(
                        requestedBy, file.Records, options.Value.BatchSize, clock.GetUtcNow().UtcDateTime);
                    load.Source = source!.Source;
                    load.FilePath = path;
                    load.SourceIp = context.IpAddress;

                    await loads.AddAsync(load, token);

                    draft.EntityId = load.BulkLoadId.ToString(CultureInfo.InvariantCulture);
                    draft.NewValues = new { load.Source, load.Requested };

                    return new(status, load.ToResponse());
                },
                ct);

            accepted = result.Status == BulkLoadRequestStatus.Accepted;
            return result;
        }
        finally
        {
            if (!accepted && path is not null)
            {
                files.Delete(path);
            }
        }
    }

    public async Task<BulkLoadResponse?> GetAsync(int id, CancellationToken ct)
    {
        var load = await loads.FindAsync(id, ct);
        if (load is null)
        {
            return null;
        }

        var errors = load.Failed > 0 ? await loads.ListErrorsAsync(id, ct) : [];
        return load.ToResponse(errors);
    }

    /// <summary>Página de cargas, o null si el tamaño supera el máximo configurado (R29F).</summary>
    public async Task<BulkLoadListResponse?> ListAsync(BulkLoadListQuery query, CancellationToken ct)
    {
        if (query.PageSize > pagination.Value.MaxPageSize)
        {
            return null;
        }

        var offset = ((long)query.Page - 1) * query.PageSize;
        var (items, totalCount) = offset > int.MaxValue
            ? ([], 0)
            : await loads.ListAsync((int)offset, query.PageSize, ct);

        return new BulkLoadListResponse
        {
            Items = [.. items.Select(load => load.ToResponse())],
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)(((long)totalCount + query.PageSize - 1) / query.PageSize),
            MaxProducts = options.Value.MaxProducts,
        };
    }

    /// <summary>La carga se detiene al terminar el lote en curso (R31F).</summary>
    public Task<BulkLoadActionResult> CancelAsync(int id, CancellationToken ct) =>
        ActAsync(
            AuditActions.Cancel,
            id,
            "La carga ya terminó.",
            token => loads.TryCancelAsync(id, clock.GetUtcNow().UtcDateTime, token),
            ct);

    /// <summary>Procesa solo los lotes que no se confirmaron (R32F).</summary>
    public Task<BulkLoadActionResult> RetryAsync(int id, CancellationToken ct) =>
        ActAsync(
            AuditActions.Retry,
            id,
            "Solo se reintenta una carga Parcial o Fallida.",
            token => loads.TryRetryAsync(id, token),
            ct);

    /// <summary>Retira lo que la carga creó, con motivo (R33F, R73F, R25F).</summary>
    public async Task<BulkLoadUndoResult> UndoAsync(int id, string reason, CancellationToken ct)
    {
        var draft = Draft(AuditActions.Undo, id);
        draft.Reason = reason.Trim();
        BulkLoadUndo? undone = null;

        var status = await audit.RunAsync(
            draft,
            async token =>
            {
                undone = await loads.TryUndoAsync(id, context.UserId, clock.GetUtcNow().UtcDateTime, token);
                if (undone is null)
                {
                    return await RejectAsync(draft, id, "La carga no se puede deshacer.", token);
                }

                draft.NewValues = new
                {
                    Deleted = undone.Deleted.Count,
                    Discontinued = undone.Discontinued.Count,
                };
                return BulkLoadActionStatus.Done;
            },
            ct);

        if (status != BulkLoadActionStatus.Done)
        {
            return new(status);
        }

        // Después de confirmar: el detalle en caché de esos productos ya no vale (R36NF).
        foreach (var productId in undone!.Deleted.Concat(undone.Discontinued))
        {
            cache.Remove(CatalogCacheKeys.Product(productId));
        }

        var load = await loads.FindAsync(id, ct);
        return new(status, new(load!.ToResponse(), undone.Deleted.Count, undone.Discontinued.Count));
    }

    private async Task<BulkLoadActionResult> ActAsync(
        string action,
        int id,
        string rejection,
        Func<CancellationToken, Task<bool>> apply,
        CancellationToken ct)
    {
        var draft = Draft(action, id);
        var status = await audit.RunAsync(
            draft,
            async token => await apply(token)
                ? BulkLoadActionStatus.Done
                : await RejectAsync(draft, id, rejection, token),
            ct);

        return status == BulkLoadActionStatus.Done
            ? new(status, (await loads.FindAsync(id, ct))!.ToResponse())
            : new(status);
    }

    private async Task<BulkLoadActionStatus> RejectAsync(
        AuditDraft draft,
        int id,
        string rejection,
        CancellationToken ct)
    {
        var exists = await loads.FindAsync(id, ct) is not null;
        draft.Failure = exists ? rejection : "La carga no existe.";

        return exists ? BulkLoadActionStatus.NotAllowed : BulkLoadActionStatus.NotFound;
    }

    private static AuditDraft Draft(string action, int id) =>
        new(action, AuditEntities.BulkLoad) { EntityId = id.ToString(CultureInfo.InvariantCulture) };

    /// <summary>Un evento por solicitud, no por registro generado (R22F).</summary>
    private Task<BulkLoadRequestResult> AuditedAsync(
        GenerateBulkLoadRequest request,
        int requestedBy,
        BulkLoadTarget target,
        Func<CancellationToken, Task<BulkLoadRequestStatus>> check,
        CancellationToken ct)
    {
        var draft = new AuditDraft(AuditActions.Generate, AuditEntities.BulkLoad);

        return audit.RunAsync(
            draft,
            async token =>
            {
                var status = request.Count > options.Value.MaxProducts
                    ? BulkLoadRequestStatus.CountAboveMaximum
                    : await check(token);

                if (status != BulkLoadRequestStatus.Accepted)
                {
                    draft.Failure = status switch
                    {
                        BulkLoadRequestStatus.CountAboveMaximum => "La cantidad supera el máximo configurado.",
                        BulkLoadRequestStatus.MissingCategories => "Faltan las categorías obligatorias.",
                        _ => "Faltan clientes, vendedores o productos.",
                    };
                    return new BulkLoadRequestResult(status);
                }

                var load = BulkLoad.Request(
                    requestedBy,
                    request.Count!.Value,
                    options.Value.BatchSize,
                    clock.GetUtcNow().UtcDateTime,
                    target);
                load.Seed = random.Next(0, int.MaxValue);
                load.SourceIp = context.IpAddress;

                await loads.AddAsync(load, token);

                draft.EntityId = load.BulkLoadId.ToString(CultureInfo.InvariantCulture);
                draft.NewValues = new { Target = target.ToString(), load.Requested };

                return new(BulkLoadRequestStatus.Accepted, load.ToResponse());
            },
            ct);
    }
}
