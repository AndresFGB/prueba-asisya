using Catalog.Application.Health;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("health")]
public class HealthController(IDatabaseStatus database) : ControllerBase
{
    /// <summary>Indica si la API está operativa y alcanza la base de datos (R42F).</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<HealthResponse>> Get(CancellationToken cancellationToken) =>
        await database.IsReachableAsync(cancellationToken)
            ? new HealthResponse("Healthy")
            : Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "La base de datos no está disponible.");
}

public sealed record HealthResponse(string Status);
