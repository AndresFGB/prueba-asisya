using Catalog.Application.Shippers;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("shippers")]
public class ShippersController(ShipperService shippers) : ControllerBase
{
    /// <summary>Lista transportadoras (R63F).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ShipperResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ShipperResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await shippers.ListAsync(cancellationToken));
}
