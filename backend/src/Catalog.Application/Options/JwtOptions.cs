namespace Catalog.Application.Options;

/// <summary>
/// Token JWT (R01F, R35NF, S-09). Sección <c>Jwt</c>. La clave de firma llega solo por variable
/// de entorno o User Secrets (R08NF).
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Longitud mínima en bytes de la clave para HS256.</summary>
    public const int MinSigningKeyBytes = 32;

    public string SigningKey { get; set; } = string.Empty;

    public string Issuer { get; set; } = "catalog-api";

    public string Audience { get; set; } = "catalog-spa";

    public int ExpirationMinutes { get; set; } = 60;
}
