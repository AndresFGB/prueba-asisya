using Catalog.Api.Audit;
using Catalog.Api.Authentication;
using Catalog.Api.BulkLoads;
using Catalog.Api.Configuration;
using Catalog.Api.Database;
using Catalog.Api.Errors;
using Catalog.Api.OpenApi;
using Catalog.Application.Audit;
using Catalog.Application.BulkLoads;
using Catalog.Application.Categories;
using Catalog.Application.Customers;
using Catalog.Application.Employees;
using Catalog.Application.Orders;
using Catalog.Application.Products;
using Catalog.Application.Reports;
using Catalog.Application.Shippers;
using Catalog.Application.Suppliers;
using Catalog.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddCatalogOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DatabaseUnavailableHandler>();
builder.Services.AddCatalogOptions();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddCatalogSecurity();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<ProductExportService>();
builder.Services.AddScoped<SupplierService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<EmployeeService>();
builder.Services.AddScoped<ShipperService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditContext, HttpAuditContext>();
builder.Services.AddScoped<BulkLoadService>();
builder.Services.AddScoped<BulkLoadProcessor>();
builder.Services.AddScoped<IProductGenerator, ProductGenerator>();
builder.Services.AddScoped<IProductSource, GeneratorProductSource>();
builder.Services.AddScoped<OrderBulkLoadProcessor>();
builder.Services.AddScoped<IOrderGenerator, OrderGenerator>();
builder.Services.AddHostedService<BulkLoadWorker>();
builder.Services.AddOptions<ForwardedHeadersOptions>().Configure<IConfiguration>((options, configuration) =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    // Por defecto solo se confía en loopback. En Docker Compose la API no publica puerto: solo Nginx la alcanza.
    if (configuration.GetValue<bool>("ForwardedHeaders:TrustAllProxies"))
    {
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    }
});

var app = builder.Build();

if (args is [DatabaseInitializer.Command])
{
    await DatabaseInitializer.RunAsync(app.Services);
    return;
}

app.UseForwardedHeaders();

// En todos los entornos: la página de excepciones de desarrollo mostraría cabeceras y mensajes (R30NF).
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UsePathBase("/api");

// Explícito para que las rutas se resuelvan después de quitar el prefijo.
app.UseRouting();

// Antes de la autenticación: la petición previa del navegador no lleva token.
app.UseCors();

// Middleware, no endpoint: va antes de la autorización porque la política por defecto lo bloquearía.
// La ruta del documento es relativa para que funcione con el prefijo /api y detrás de Nginx.
app.UseSwaggerUI(options => options.SwaggerEndpoint("../openapi/v1.json", "Catalog API"));
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi().AllowAnonymous();

app.MapControllers();

app.Run();

/// <summary>Punto de entrada; público para <c>WebApplicationFactory</c> en las pruebas de integración.</summary>
public partial class Program;
