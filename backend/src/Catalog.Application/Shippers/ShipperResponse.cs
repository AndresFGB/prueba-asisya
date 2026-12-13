namespace Catalog.Application.Shippers;

public sealed class ShipperResponse
{
    public int ShipperId { get; init; }

    public string CompanyName { get; init; } = string.Empty;

    public string? Phone { get; init; }
}
