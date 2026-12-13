using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace Catalog.Api.OpenApi;

public static class OpenApiRegistration
{
    private const string Scheme = "Bearer";

    /// <summary>Especificación OpenAPI con las rutas que exigen token marcadas (R41F).</summary>
    public static IServiceCollection AddCatalogOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[Scheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                };
                return Task.CompletedTask;
            });

            // El contrato del SRS 0.6 usa camelCase para los parámetros de consulta; el generador
            // publica el nombre de la propiedad en C#. El enlace de consulta no distingue mayúsculas.
            options.AddOperationTransformer((operation, _, _) =>
            {
                foreach (var parameter in operation.Parameters ?? [])
                {
                    if (parameter.In == ParameterLocation.Query
                        && parameter is OpenApiParameter concrete
                        && concrete.Name is { Length: > 0 } name)
                    {
                        concrete.Name = JsonNamingPolicy.CamelCase.ConvertName(name);
                    }
                }

                return Task.CompletedTask;
            });

            // La protección es por defecto (R05NF): exige token todo lo que no sea anónimo.
            options.AddOperationTransformer((operation, context, _) =>
            {
                if (context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
                {
                    return Task.CompletedTask;
                }

                operation.Security =
                [
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(Scheme, context.Document)] = [],
                    },
                ];
                operation.Responses ??= [];
                operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Unauthorized" });
                return Task.CompletedTask;
            });
        });
}
