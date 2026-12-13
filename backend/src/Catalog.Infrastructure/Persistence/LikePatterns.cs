namespace Catalog.Infrastructure.Persistence;

/// <summary>Patrones de <c>ILIKE</c> con el texto del usuario escapado: \ % y _ son literales (R06NF).</summary>
internal static class LikePatterns
{
    public const string Escape = "\\";

    public static string Contains(string value)
    {
        var escaped = value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

        return $"%{escaped}%";
    }
}
