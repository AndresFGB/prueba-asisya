using Catalog.Application.Audit;
using Catalog.Application.Products;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("audit")]
public class AuditController(AuditService audit) : ControllerBase
{
    /// <summary>Eventos de auditoría con filtros (R27F).</summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<AuditResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<AuditResponse>>> List(
        [FromQuery] AuditQuery query,
        CancellationToken cancellationToken)
    {
        var page = await audit.ListAsync(query, cancellationToken);

        if (page is null)
        {
            ModelState.AddModelError(nameof(AuditQuery.PageSize), "El tamaño de página supera el máximo configurado.");
            return ValidationProblem(ModelState);
        }

        return page;
    }
}
