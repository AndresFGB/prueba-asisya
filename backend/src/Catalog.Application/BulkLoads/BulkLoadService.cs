using Catalog.Application.Categories;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Catalog.Application.BulkLoads;

/// <summary>Registro y consulta de cargas masivas (R05F, R06F, R28F, diseño D2).</summary>
public sealed class BulkLoadService(
    IBulkLoadRepository loads,
    ICategoryRepository categories,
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

        var load = BulkLoad.Request(
            requestedBy,
            request.Count!.Value,
            options.Value.BatchSize,
            clock.GetUtcNow().UtcDateTime);

        await loads.AddAsync(load, ct);

        return new(BulkLoadRequestStatus.Accepted, load.ToResponse());
    }

    public async Task<BulkLoadResponse?> GetAsync(int id, CancellationToken ct)
    {
        var load = await loads.FindAsync(id, ct);
        return load?.ToResponse();
    }
}
