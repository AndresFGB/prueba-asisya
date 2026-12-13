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
    TimeProvider clock)
{
    public async Task<BulkLoadRequestResult> RequestAsync(
        GenerateBulkLoadRequest request,
        int requestedBy,
        CancellationToken ct)
    {
        if (request.Count > options.Value.MaxProducts)
        {
            return new(BulkLoadRequestStatus.CountAboveMaximum);
        }

        if (await categories.FindByNameAsync(BulkLoadCategories.ServersName, ct) is null
            || await categories.FindByNameAsync(BulkLoadCategories.CloudName, ct) is null)
        {
            return new(BulkLoadRequestStatus.MissingCategories);
        }

        return await AddAsync(request, requestedBy, BulkLoadTarget.Productos, ct);
    }

    /// <summary>Registra una generación de órdenes (R71F).</summary>
    public async Task<BulkLoadRequestResult> RequestOrdersAsync(
        GenerateBulkLoadRequest request,
        int requestedBy,
        CancellationToken ct)
    {
        if (request.Count > options.Value.MaxProducts)
        {
            return new(BulkLoadRequestStatus.CountAboveMaximum);
        }

        if (!await orderStore.HasSeedDataAsync(ct))
        {
            return new(BulkLoadRequestStatus.MissingSalesData);
        }

        return await AddAsync(request, requestedBy, BulkLoadTarget.Ordenes, ct);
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

    private async Task<BulkLoadRequestResult> AddAsync(
        GenerateBulkLoadRequest request,
        int requestedBy,
        BulkLoadTarget target,
        CancellationToken ct)
    {
        var load = BulkLoad.Request(
            requestedBy,
            request.Count!.Value,
            options.Value.BatchSize,
            clock.GetUtcNow().UtcDateTime,
            target);

        await loads.AddAsync(load, ct);

        return new(BulkLoadRequestStatus.Accepted, load.ToResponse());
    }
}
