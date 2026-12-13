using System.Globalization;
using Catalog.Application.Audit;
using Catalog.Application.Categories;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Catalog.Application.BulkLoads;

/// <summary>Registro y consulta de cargas masivas (R05F, R06F, R28F, diseño D2).</summary>
public sealed class BulkLoadService(
    IBulkLoadRepository loads,
    ICategoryRepository categories,
    IOrderBulkLoadStore orderStore,
    IOptions<BulkLoadOptions> options,
    TimeProvider clock,
    IAuditTrail audit)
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

                await loads.AddAsync(load, token);

                draft.EntityId = load.BulkLoadId.ToString(CultureInfo.InvariantCulture);
                draft.NewValues = new { Target = target.ToString(), load.Requested };

                return new(BulkLoadRequestStatus.Accepted, load.ToResponse());
            },
            ct);
    }
}
