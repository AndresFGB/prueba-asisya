using Catalog.Application.Audit;
using Catalog.Application.Auth;
using Catalog.Application.BulkLoads;
using Catalog.Application.Caching;
using Catalog.Application.Categories;
using Catalog.Application.Customers;
using Catalog.Application.Employees;
using Catalog.Application.Health;
using Catalog.Application.Orders;
using Catalog.Application.Products;
using Catalog.Application.Reports;
using Catalog.Application.Shippers;
using Catalog.Application.Suppliers;
using Catalog.Infrastructure.BulkLoads;
using Catalog.Infrastructure.Caching;
using Catalog.Infrastructure.Csv;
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

        services.AddMemoryCache();
        services.AddSingleton<ICatalogCache, MemoryCatalogCache>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IShipperRepository, ShipperRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<IAuditRepository, AuditRepository>();
        services.AddScoped<IBulkLoadRepository, BulkLoadRepository>();
        services.AddSingleton<IProductExporter, CsvProductExporter>();
        services.AddSingleton<ImportFileStore>();
        services.AddSingleton<IImportFileStore>(provider => provider.GetRequiredService<ImportFileStore>());
        services.AddScoped<CsvProductSource>();
        services.AddScoped<IProductSource>(provider => provider.GetRequiredService<CsvProductSource>());
        services.AddScoped<IProductFileSource>(provider => provider.GetRequiredService<CsvProductSource>());
        services.AddScoped<IBulkLoadQueue, BulkLoadQueue>();
        services.AddScoped<IBulkLoadWriter, BulkLoadWriter>();
        services.AddScoped<IOrderBulkLoadStore, OrderBulkLoadStore>();
        services.AddSingleton<IRandomSource, SystemRandomSource>();
        services.AddSingleton<IRandomSourceFactory, SeededRandomSourceFactory>();
        services.AddScoped<IDatabaseStatus, DatabaseStatus>();

        return services;
    }
}
