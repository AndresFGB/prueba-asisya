namespace Catalog.Application.Options;

/// <summary>
/// Token JWT (R35NF, S-09). Sección <c>Jwt</c>. La clave de firma se agrega en el bloque 03 y
/// llega solo por variable de entorno (R08NF).
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public int ExpirationMinutes { get; set; } = 60;
}
