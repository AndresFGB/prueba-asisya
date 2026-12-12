using System.Security.Cryptography;

namespace Catalog.IntegrationTests.Infrastructure;

/// <summary>Secretos generados en ejecución: el repositorio no contiene ninguno (R08NF, diseño D10).</summary>
public static class TestSecrets
{
    public static string NewSecret() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
}
