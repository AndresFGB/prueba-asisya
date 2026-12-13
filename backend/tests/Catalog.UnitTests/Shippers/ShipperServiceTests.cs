using Catalog.Application.Shippers;
using Catalog.Domain.Entities;
using Moq;

namespace Catalog.UnitTests.Shippers;

/// <summary>Consulta de transportadoras (R63F).</summary>
public class ShipperServiceTests
{
    [Fact]
    public async Task List_maps_name_and_phone()
    {
        var shippers = new Mock<IShipperRepository>(MockBehavior.Strict);
        shippers.Setup(repository => repository.ListAsync(CancellationToken.None))
            .ReturnsAsync([new Shipper { ShipperId = 1, CompanyName = "Cóndor", Phone = "555" }]);

        var shipper = Assert.Single(await new ShipperService(shippers.Object).ListAsync(CancellationToken.None));

        Assert.Equal((1, "Cóndor", "555"), (shipper.ShipperId, shipper.CompanyName, shipper.Phone));
    }
}
