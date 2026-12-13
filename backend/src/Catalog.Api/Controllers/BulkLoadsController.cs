using System.Globalization;
using System.Security.Claims;
using Catalog.Application.BulkLoads;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Catalog.Api.Controllers;

/// <summary>Cargas masivas de productos (R05F, R06F, R28F, R40F).</summary>
[ApiController]
public class BulkLoadsController(BulkLoadService loads) : ControllerBase
{
    /// <summary>Registra la generación masiva y responde 202 (R05F, R06F).</summary>
    [HttpPost("products/bulk-loads/generate")]
    [HttpPost("Product")]
    [ProducesResponseType<BulkLoadResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BulkLoadResponse>> Generate(
        GenerateBulkLoadRequest request,
        CancellationToken cancellationToken)
    {
        var requestedBy = int.Parse(
            User.FindFirstValue(JwtRegisteredClaimNames.Sub)!,
            CultureInfo.InvariantCulture);

        var result = await loads.RequestAsync(request, requestedBy, cancellationToken);

        switch (result.Status)
        {
            case BulkLoadRequestStatus.CountAboveMaximum:
                ModelState.AddModelError(
                    nameof(GenerateBulkLoadRequest.Count),
                    "La cantidad supera el máximo configurado.");
                return ValidationProblem(ModelState);
            case BulkLoadRequestStatus.MissingCategories:
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Deben existir las categorías SERVIDORES y CLOUD.");
            default:
                var load = result.Load!;
                return AcceptedAtAction(nameof(Get), new { id = load.BulkLoadId }, load);
        }
    }

    /// <summary>Estado y avance de una carga (R28F).</summary>
    [HttpGet("products/bulk-loads/{id}")]
    [ProducesResponseType<BulkLoadResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BulkLoadResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var load = await loads.GetAsync(id, cancellationToken);

        return load is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "La carga no existe.")
            : load;
    }
}
