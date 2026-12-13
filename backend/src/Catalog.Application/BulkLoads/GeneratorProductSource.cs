using Catalog.Application.Categories;
using Catalog.Domain.Entities;

namespace Catalog.Application.BulkLoads;

/// <summary>Fuente de productos aleatorios (R05F, R06F, R34NF).</summary>
public sealed class GeneratorProductSource(
    ICategoryRepository categories,
    IProductGenerator generator,
    IRandomSourceFactory random) : IProductSource
{
    public const string MissingCategories = "SinCategorias";

    public string Source => BulkLoad.GeneratorSource;

    public IProductReader Open(BulkLoad load) => new Reader(this, load);

    private sealed class Reader(GeneratorProductSource source, BulkLoad load) : IProductReader
    {
        private BulkLoadCategories? _ids;
        private bool _looked;

        public async Task<ProductBatch> ReadAsync(int batchNumber, CancellationToken ct)
        {
            if (!_looked)
            {
                _ids = await source.FindCategoriesAsync(ct);
                _looked = true;
            }

            if (_ids is null)
            {
                throw new ProductSourceException(MissingCategories, "Faltan las categorías SERVIDORES y CLOUD.");
            }

            // Misma semilla y lote, mismos productos (R24NF).
            var seed = unchecked(((load.Seed ?? load.BulkLoadId) * 397) ^ batchNumber);
            var products = source.Generate(load.SizeOf(batchNumber), load.BulkLoadId, _ids, seed);
            for (var index = 0; index < products.Count; index++)
            {
                products[index].LoadPosition = load.FirstRowOf(batchNumber) + index;
            }

            return new(products, []);
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private async Task<BulkLoadCategories?> FindCategoriesAsync(CancellationToken ct)
    {
        var servers = await categories.FindByNameAsync(BulkLoadCategories.ServersName, ct);
        var cloud = await categories.FindByNameAsync(BulkLoadCategories.CloudName, ct);

        return servers is null || cloud is null ? null : new(servers.CategoryId, cloud.CategoryId);
    }

    private IReadOnlyList<Product> Generate(int count, int bulkLoadId, BulkLoadCategories ids, int seed) =>
        generator.Generate(count, bulkLoadId, ids, random.Create(seed));
}
