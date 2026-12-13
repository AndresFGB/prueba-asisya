using System.Diagnostics.CodeAnalysis;

namespace Catalog.Application.Caching;

/// <summary>
/// Caché en memoria de las lecturas frecuentes (R35NF, AD-08, diseño D5). Nunca guarda nulos:
/// el valor de <c>Set</c> no es anulable y quien consulta decide si el resultado se guarda.
/// </summary>
public interface ICatalogCache
{
    bool TryGet<T>(string key, [NotNullWhen(true)] out T? value)
        where T : class;

    void Set<T>(string key, T value)
        where T : class;

    void Remove(string key);
}
