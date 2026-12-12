using Catalog.Api.Authentication;
using Catalog.Api.Configuration;
using Catalog.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddCatalogOptions();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddCatalogSecurity();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

var app = builder.Build();

app.UseForwardedHeaders();

// En todos los entornos: la página de excepciones de desarrollo mostraría cabeceras y mensajes (R30NF).
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UsePathBase("/api");

// Explícito para que las rutas se resuelvan después de quitar el prefijo.
app.UseRouting();

// Antes de la autenticación: la petición previa del navegador no lleva token.
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapControllers();

app.Run();

/// <summary>Punto de entrada; público para <c>WebApplicationFactory</c> en las pruebas de integración.</summary>
public partial class Program;
