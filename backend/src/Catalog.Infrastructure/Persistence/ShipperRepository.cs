using Catalog.Application.Shippers;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Persistence;

public class ShipperRepository(CatalogDbContext context) : IShipperRepository
{
    public async Task<IReadOnlyList<Shipper>> ListAsync(CancellationToken cancellationToken) =>
        await context.Shippers.AsNoTracking()
            .OrderBy(shipper => shipper.ShipperId)
            .ToListAsync(cancellationToken);
}
