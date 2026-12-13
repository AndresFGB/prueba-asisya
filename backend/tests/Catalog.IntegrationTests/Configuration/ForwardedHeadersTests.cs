using Catalog.IntegrationTests.Infrastructure;
using Catalog.IntegrationTests.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Catalog.IntegrationTests.Configuration;

/// <summary>Confianza en las cabeceras reenviadas por Nginx (ARQUITECTURA §4.5).</summary>
[Collection(PostgresCollection.Name)]
public class ForwardedHeadersTests(PostgresFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public void Only_known_proxies_are_trusted_by_default()
    {
        var options = Read(Factory.Services);

        Assert.NotEmpty(options.KnownIPNetworks);
    }

    [Fact]
    public async Task Any_proxy_is_trusted_when_configured()
    {
        await using var factory = new ApiFactory(ConnectionString).WithWebHostBuilder(
            builder => builder.UseSetting("ForwardedHeaders:TrustAllProxies", "true"));

        var options = Read(factory.Services);

        Assert.Empty(options.KnownIPNetworks);
        Assert.Empty(options.KnownProxies);
    }

    private static ForwardedHeadersOptions Read(IServiceProvider services) =>
        services.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;
}
