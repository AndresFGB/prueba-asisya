namespace Catalog.Application.Options;

/// <summary>Reúne los errores de parámetros que deben ser mayores que 0.</summary>
internal static class PositiveValues
{
    public static IEnumerable<string> Check(string section, params (string Name, int Value)[] values) =>
        values
            .Where(value => value.Value <= 0)
            .Select(value => $"{section}:{value.Name} debe ser mayor que 0 (valor actual: {value.Value}).");
}
