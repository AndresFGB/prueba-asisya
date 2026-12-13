using Microsoft.Extensions.Internal;

namespace Catalog.IntegrationTests.Infrastructure;

/// <summary>Reloj que solo avanza cuando la prueba lo pide.</summary>
public sealed class FakeClock : ISystemClock
{
    public DateTimeOffset UtcNow { get; private set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public void Advance(TimeSpan time) => UtcNow += time;
}
