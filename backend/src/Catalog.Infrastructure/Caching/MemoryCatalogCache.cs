using System.Diagnostics.CodeAnalysis;
using Catalog.Application.Caching;
using Catalog.Application.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Catalog.Infrastructure.Caching;

/// <summary>
/// Caché en memoria con la expiración de <see cref="CacheOptions"/> (R35NF, AD-08, diseño D5).
/// Registra cada acierto y cada fallo en nivel <c>Debug</c>.
/// </summary>
public sealed partial class MemoryCatalogCache(
    IMemoryCache cache,
    IOptions<CacheOptions> options,
    ILogger<MemoryCatalogCache> logger) : ICatalogCache
{
    public bool TryGet<T>(string key, [NotNullWhen(true)] out T? value)
        where T : class
    {
        if (cache.TryGetValue(key, out var found) && found is T typed)
        {
            LogHit(logger, key);
            value = typed;
            return true;
        }

        LogMiss(logger, key);
        value = null;
        return false;
    }

    public void Set<T>(string key, T value)
        where T : class =>
        cache.Set(key, value, TimeSpan.FromSeconds(options.Value.DurationSeconds));

    public void Remove(string key) => cache.Remove(key);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Caché: acierto para {Key}.")]
    private static partial void LogHit(ILogger logger, string key);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Caché: fallo para {Key}.")]
    private static partial void LogMiss(ILogger logger, string key);
}
