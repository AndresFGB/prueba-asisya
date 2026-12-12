using Catalog.Api.Authentication;
using Catalog.Application.Options;
using Catalog.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Catalog.IntegrationTests.Configuration;

/// <summary>
/// R35NF: un parámetro cambia por variable de entorno al reiniciar, sin recompilar, y un valor
/// inválido impide arrancar. No necesita base de datos: la API no se conecta al arrancar.
/// </summary>
[Collection(EnvironmentCollection.Name)]
public class OptionsBindingTests
{
    private const string DummyConnectionString = "Host=localhost;Port=1;Database=sin_conexion;Username=x;Password=x";

    [Fact]
    public void Defaults_come_from_appsettings()
    {
        using var scope = new EnvironmentScope(("ConnectionStrings__Catalog", DummyConnectionString));
        using var factory = CreateFactory();

        var pagination = factory.Services.GetRequiredService<IOptions<PaginationOptions>>().Value;
        var bulkLoad = factory.Services.GetRequiredService<IOptions<BulkLoadOptions>>().Value;

        Assert.Equal(20, pagination.DefaultPageSize);
        Assert.Equal(100, pagination.MaxPageSize);
        Assert.Equal(5_000, bulkLoad.BatchSize);
        Assert.Equal(60, factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value.ExpirationMinutes);
        Assert.Equal(30, factory.Services.GetRequiredService<IOptions<CacheOptions>>().Value.DurationSeconds);
    }

    [Fact]
    public void Max_page_size_changes_through_an_environment_variable()
    {
        using var scope = new EnvironmentScope(
            ("ConnectionStrings__Catalog", DummyConnectionString),
            ("Pagination__MaxPageSize", "50"));
        using var factory = CreateFactory();

        var pagination = factory.Services.GetRequiredService<IOptions<PaginationOptions>>().Value;

        Assert.Equal(50, pagination.MaxPageSize);
    }

    [Fact]
    public void Invalid_value_prevents_startup_naming_the_parameter()
    {
        using var scope = new EnvironmentScope(
            ("ConnectionStrings__Catalog", DummyConnectionString),
            ("BulkLoad__BatchSize", "0"));
        using var factory = CreateFactory();

        var exception = Assert.ThrowsAny<Exception>(() => factory.Services);

        Assert.Contains("BulkLoad:BatchSize", AllMessages(exception), StringComparison.Ordinal);
    }

    /// <summary>
    /// R08NF: sin la variable de entorno (y en Production, donde no se cargan User Secrets) el host
    /// no arranca y el mensaje nombra la variable esperada. Production evita que los User Secrets
    /// del desarrollador oculten la falta de la cadena.
    /// </summary>
    [Fact]
    public void Missing_connection_string_prevents_startup_naming_the_variable()
    {
        using var scope = new EnvironmentScope(("ConnectionStrings__Catalog", null));
        using var factory = CreateFactory()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Production"));

        var exception = Assert.ThrowsAny<Exception>(() => factory.Services);

        Assert.Contains("ConnectionStrings__Catalog", AllMessages(exception), StringComparison.Ordinal);
    }

    /// <summary>R08NF: sin la clave de firma el host no arranca y el mensaje nombra el parámetro.</summary>
    [Fact]
    public void Missing_signing_key_prevents_startup_naming_the_parameter()
    {
        using var scope = new EnvironmentScope(
            ("ConnectionStrings__Catalog", DummyConnectionString),
            ("Jwt__SigningKey", null));
        using var factory = CreateFactory()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Production"));

        var exception = Assert.ThrowsAny<Exception>(() => factory.Services);

        Assert.Contains("Jwt:SigningKey", AllMessages(exception), StringComparison.Ordinal);
    }

    /// <summary>Sin la siembra del administrador, que es lo único que se conecta al arrancar.</summary>
    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            var seeding = services.Single(descriptor => descriptor.ImplementationType == typeof(AdminSeedingService)
                && descriptor.ServiceType == typeof(IHostedService));
            services.Remove(seeding);
        }));

    private static string AllMessages(Exception exception)
    {
        var messages = new List<string>();
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            messages.Add(current.Message);
            if (current is AggregateException aggregate)
            {
                messages.AddRange(aggregate.InnerExceptions.Select(inner => inner.Message));
            }
        }

        return string.Join(Environment.NewLine, messages);
    }

    /// <summary>Define variables de entorno durante la prueba y restaura las anteriores al terminar.</summary>
    private sealed class EnvironmentScope : IDisposable
    {
        private readonly Dictionary<string, string?> _previous = [];

        public EnvironmentScope(params (string Name, string? Value)[] overrides)
        {
            // Secretos ficticios y aleatorios que el arranque exige; cada prueba puede sustituirlos.
            var variables = new Dictionary<string, string?>
            {
                ["Jwt__SigningKey"] = TestSecrets.NewSecret(),
                ["Admin__UserName"] = "admin",
                ["Admin__Password"] = TestSecrets.NewSecret(),
            };
            foreach (var (name, value) in overrides)
            {
                variables[name] = value;
            }

            foreach (var (name, value) in variables)
            {
                _previous[name] = Environment.GetEnvironmentVariable(name);
                Environment.SetEnvironmentVariable(name, value);
            }
        }

        public void Dispose()
        {
            foreach (var (name, value) in _previous)
            {
                Environment.SetEnvironmentVariable(name, value);
            }
        }
    }
}
