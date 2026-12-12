using Catalog.Application.Auth;
using Catalog.Application.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;

namespace Catalog.Api.Authentication;

public static class SecurityRegistration
{
    /// <summary>
    /// Autenticación JWT, protección por defecto (R05NF) y CORS del origen de la SPA (R37NF).
    /// </summary>
    public static IServiceCollection AddCatalogSecurity(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        services.AddSingleton<DecoyPasswordHash>();
        services.AddScoped<AuthService>();
        services.AddScoped<AdminSeeder>();
        services.AddHostedService<AdminSeedingService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters.ValidIssuer = jwt.Value.Issuer;
                bearer.TokenValidationParameters.ValidAudience = jwt.Value.Audience;
                bearer.TokenValidationParameters.IssuerSigningKey = JwtTokenIssuer.SigningKey(jwt.Value);
                bearer.TokenValidationParameters.ClockSkew = TimeSpan.Zero;
            });

        // Todo endpoint exige token salvo que se marque [AllowAnonymous]: uno nuevo nace protegido.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IOptions<SpaCorsOptions>>((cors, spa) => cors.AddDefaultPolicy(policy =>
            {
                if (!string.IsNullOrEmpty(spa.Value.SpaOrigin))
                {
                    policy.WithOrigins(spa.Value.SpaOrigin).AllowAnyHeader().AllowAnyMethod();
                }
            }));

        return services;
    }
}
