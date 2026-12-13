namespace Catalog.Application.Shippers;

/// <summary>Consulta de transportadoras (R63F).</summary>
public sealed class ShipperService(IShipperRepository shippers)
{
    public async Task<IReadOnlyList<ShipperResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var found = await shippers.ListAsync(cancellationToken);

        return [.. found.Select(shipper => shipper.ToResponse())];
    }
}
