using Catalog.Domain.Entities;

namespace Catalog.Application.Shippers;

public static class ShipperMappings
{
    public static ShipperResponse ToResponse(this Shipper shipper) =>
        new()
        {
            ShipperId = shipper.ShipperId,
            CompanyName = shipper.CompanyName,
            Phone = shipper.Phone,
        };
}
