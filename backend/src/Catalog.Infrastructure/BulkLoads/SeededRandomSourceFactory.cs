using Catalog.Application.BulkLoads;

namespace Catalog.Infrastructure.BulkLoads;

public sealed class SeededRandomSourceFactory : IRandomSourceFactory
{
    public IRandomSource Create(int seed) => new SeededRandomSource(new Random(seed));

    private sealed class SeededRandomSource(Random random) : IRandomSource
    {
        public int Next(int minInclusive, int maxExclusive) => random.Next(minInclusive, maxExclusive);
    }
}
