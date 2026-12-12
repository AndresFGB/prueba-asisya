using Catalog.Application.Auth;
using Catalog.Application.Categories;
using Catalog.Application.Health;
using Catalog.Application.Products;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Catalog.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registra la persistencia sobre PostgreSQL. Falla al arrancar si no hay cadena de conexión.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = ConnectionStrings.GetCatalog(configuration);

        services.AddDbContext<CatalogDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IDatabaseStatus, DatabaseStatus>();

        return services;
    }
}
