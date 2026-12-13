using Catalog.Application.BulkLoads;

namespace Catalog.Infrastructure.BulkLoads;

/// <summary>Fuente real de aleatoriedad, compartida y sin estado propio (diseño D7).</summary>
public sealed class SystemRandomSource : IRandomSource
{
    public int Next(int minInclusive, int maxExclusive) =>
        Random.Shared.Next(minInclusive, maxExclusive);
}
