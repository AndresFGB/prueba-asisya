using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using Catalog.Application.BulkLoads;
using Catalog.Application.Validation;
using Catalog.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Catalog.Api.Controllers;

/// <summary>Cargas masivas de productos y de órdenes (R05F, R06F, R28F–R34F, R40F, R71F).</summary>
[ApiController]
public class BulkLoadsController(BulkLoadService loads) : ControllerBase
{
    /// <summary>Tope del archivo importado; Nginx admite lo mismo (IMPORT_MAX_BODY_SIZE).</summary>
    public const int MaxImportBytes = 100 * 1024 * 1024;

    /// <summary>Importa productos desde un CSV y responde 202 (R34F).</summary>
    [HttpPost("products/bulk-loads/import")]
    [RequestSizeLimit(MaxImportBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxImportBytes)]
    [ProducesResponseType<BulkLoadResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BulkLoadResponse>> Import(IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        var result = await loads.ImportAsync(content, file.FileName, UserId(), cancellationToken);

        if (result.Status == BulkLoadRequestStatus.Accepted)
        {
            return Respond(result);
        }

        ModelState.AddModelError("file", result.Problem!);
        return ValidationProblem(ModelState);
    }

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
        var result = await loads.RequestAsync(request, UserId(), cancellationToken);

        return Respond(result);
    }

    /// <summary>Registra la generación masiva de órdenes y responde 202 (R71F).</summary>
    [HttpPost("orders/bulk-loads/generate")]
    [ProducesResponseType<BulkLoadResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BulkLoadResponse>> GenerateOrders(
        GenerateBulkLoadRequest request,
        CancellationToken cancellationToken)
    {
        var result = await loads.RequestOrdersAsync(request, UserId(), cancellationToken);

        return Respond(result);
    }

    private int UserId() =>
        int.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!, CultureInfo.InvariantCulture);

    private ActionResult<BulkLoadResponse> Respond(BulkLoadRequestResult result)
    {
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
            case BulkLoadRequestStatus.MissingSalesData:
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Debe existir al menos un cliente, un vendedor y un producto sin descontinuar.");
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

    /// <summary>Cargas, de la más reciente a la más antigua (R29F).</summary>
    [HttpGet("products/bulk-loads")]
    [ProducesResponseType<BulkLoadListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BulkLoadListResponse>> List(
        [FromQuery] BulkLoadListQuery query,
        CancellationToken cancellationToken)
    {
        var page = await loads.ListAsync(query, cancellationToken);

        if (page is null)
        {
            ModelState.AddModelError(
                nameof(BulkLoadListQuery.PageSize),
                "El tamaño de página supera el máximo configurado.");
            return ValidationProblem(ModelState);
        }

        return page;
    }

    /// <summary>Detiene una carga al terminar el lote en curso (R31F).</summary>
    [HttpPost("products/bulk-loads/{id}/cancel")]
    [ProducesResponseType<BulkLoadResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BulkLoadResponse>> Cancel(int id, CancellationToken cancellationToken)
    {
        var result = await loads.CancelAsync(id, cancellationToken);

        return result.Status == BulkLoadActionStatus.Done
            ? result.Load!
            : Rejected(result.Status, "La carga ya terminó y no se puede cancelar.");
    }

    /// <summary>Procesa los lotes que faltan de una carga Parcial o Fallida (R32F).</summary>
    [HttpPost("products/bulk-loads/{id}/retry")]
    [ProducesResponseType<BulkLoadResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BulkLoadResponse>> Retry(int id, CancellationToken cancellationToken)
    {
        var result = await loads.RetryAsync(id, cancellationToken);

        return result.Status == BulkLoadActionStatus.Done
            ? AcceptedAtAction(nameof(Get), new { id }, result.Load)
            : Rejected(result.Status, "Solo se reintenta una carga Parcial o Fallida.");
    }

    /// <summary>Deshace una carga terminada, con motivo (R33F, R73F, R25F).</summary>
    [HttpDelete("products/bulk-loads/{id}")]
    [ProducesResponseType<BulkLoadUndoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BulkLoadUndoResponse>> Undo(
        int id,
        [FromQuery, Required, StringLength(AuditLog.ReasonMaxLength), NoNullCharacter] string reason,
        CancellationToken cancellationToken)
    {
        var result = await loads.UndoAsync(id, reason, cancellationToken);

        return result.Status == BulkLoadActionStatus.Done
            ? result.Response!
            : Rejected(result.Status, "Solo se deshace una carga de productos terminada.");
    }

    private ObjectResult Rejected(BulkLoadActionStatus status, string conflict) =>
        status == BulkLoadActionStatus.NotFound
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "La carga no existe.")
            : Problem(statusCode: StatusCodes.Status409Conflict, title: conflict);
}
