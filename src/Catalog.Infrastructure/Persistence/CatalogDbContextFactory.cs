using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Catalog.Infrastructure.Persistence;

/// <summary>
/// Fábrica que usan las herramientas de EF Core (<c>dotnet ef</c>). Lee la cadena de conexión
/// de User Secrets y de la variable de entorno, que prevalece si existen ambas (diseño D9).
/// No depende del entorno del host, que las herramientas ejecutan como Production.
/// </summary>
public class CatalogDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<CatalogDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql(ConnectionStrings.GetCatalog(configuration))
            .Options;

        return new CatalogDbContext(options);
    }
}
