using Microsoft.Extensions.Configuration;

namespace Catalog.Infrastructure.Persistence;

/// <summary>
/// Lectura de la cadena de conexión (R08NF, diseño D9): variable de entorno
/// <c>ConnectionStrings__Catalog</c> o, en desarrollo, User Secrets. Nunca appsettings.
/// </summary>
public static class ConnectionStrings
{
    public const string CatalogName = "Catalog";

    public const string EnvironmentVariable = "ConnectionStrings__Catalog";

    public static string GetCatalog(IConfiguration configuration)
    {
        var value = configuration.GetConnectionString(CatalogName);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Falta la cadena de conexión '{CatalogName}'. Defina la variable de entorno " +
                $"{EnvironmentVariable} o, en desarrollo, guárdela en User Secrets: " +
                $"dotnet user-secrets set \"ConnectionStrings:{CatalogName}\" \"<cadena>\" --project backend/src/Catalog.Api");
        }

        return value;
    }
}
