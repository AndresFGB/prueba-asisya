using Catalog.Application.Options;
using Microsoft.Extensions.Options;

namespace Catalog.Api.Configuration;

public static class OptionsRegistration
{
    /// <summary>
    /// Enlaza los parámetros configurables (R35NF) a appsettings y variables de entorno
    /// (por ejemplo, <c>Pagination__MaxPageSize</c>). Un valor inválido impide arrancar.
    /// </summary>
    public static IServiceCollection AddCatalogOptions(this IServiceCollection services)
    {
        services.AddValidatedOptions<PaginationOptions, PaginationOptionsValidator>(PaginationOptions.SectionName);
        services.AddValidatedOptions<BulkLoadOptions, BulkLoadOptionsValidator>(BulkLoadOptions.SectionName);
        services.AddValidatedOptions<JwtOptions, JwtOptionsValidator>(JwtOptions.SectionName);
        services.AddValidatedOptions<CacheOptions, CacheOptionsValidator>(CacheOptions.SectionName);

        services.AddValidatedOptions<AdminOptions, AdminOptionsValidator>(AdminOptions.SectionName);
        services.AddValidatedOptions<SpaCorsOptions, SpaCorsOptionsValidator>(SpaCorsOptions.SectionName);

        return services;
    }

    private static void AddValidatedOptions<TOptions, TValidator>(this IServiceCollection services, string section)
        where TOptions : class
        where TValidator : class, IValidateOptions<TOptions>
    {
        services.AddSingleton<IValidateOptions<TOptions>, TValidator>();
        services.AddOptions<TOptions>()
            .BindConfiguration(section)
            .ValidateOnStart();
    }
}
