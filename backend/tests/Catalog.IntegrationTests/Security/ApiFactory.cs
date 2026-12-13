using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Json;
using Catalog.Application.Auth;
using Catalog.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Catalog.IntegrationTests.Security;

/// <summary>La API completa sobre una base propia, con el controlador de prueba y los registros capturados.</summary>
public sealed class ApiFactory(string connectionString, string environment = "Development")
    : WebApplicationFactory<Program>
{
    public const string SpaOrigin = "http://spa.pruebas.test";

    public string UserName { get; } = "admin";

    public string Password { get; init; } = TestSecrets.NewSecret();

    public string SigningKey { get; } = TestSecrets.NewSecret();

    public int MaxPageSize { get; init; } = 100;

    public int CacheDurationSeconds { get; init; } = 30;

    public int BulkLoadBatchSize { get; init; } = 5_000;

    public int PollIntervalMilliseconds { get; init; } = 100;

    public string ReplicaName { get; init; } = "test-replica";

    public string ImportDirectory { get; } =
        Path.Combine(Path.GetTempPath(), "catalog-imports", Guid.NewGuid().ToString("N"));

    public Action<IServiceCollection>? ConfigureExtraServices { get; init; }

    public ProbeState Probe { get; } = new();

    public ConcurrentQueue<string> Logs { get; } = new();

    public async Task<LoginResponse> LoginAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { UserName = UserName, Password = Password });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:Catalog", connectionString);
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("Admin:UserName", UserName);
        builder.UseSetting("Admin:Password", Password);
        builder.UseSetting("Cors:SpaOrigin", SpaOrigin);
        builder.UseSetting("Pagination:MaxPageSize", MaxPageSize.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("Cache:DurationSeconds", CacheDurationSeconds.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("BulkLoad:BatchSize", BulkLoadBatchSize.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting(
            "BulkLoad:PollIntervalMilliseconds",
            PollIntervalMilliseconds.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("BulkLoad:ReplicaName", ReplicaName);
        builder.UseSetting("BulkLoad:ImportDirectory", ImportDirectory);
        builder.UseSetting("Logging:LogLevel:Default", "Trace");
        builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "Trace");

        builder.ConfigureLogging(logging => logging.ClearProviders().AddProvider(new CapturingProvider(Logs)));
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(Probe);
            services.AddControllers().AddApplicationPart(typeof(ProbeController).Assembly);
            ConfigureExtraServices?.Invoke(services);
        });
    }

    private sealed class CapturingProvider(ConcurrentQueue<string> logs) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            logs.Enqueue($"{formatter(state, exception)} {exception}");

        public void Dispose()
        {
        }
    }
}
