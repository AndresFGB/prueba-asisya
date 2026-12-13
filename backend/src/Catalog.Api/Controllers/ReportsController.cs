using Catalog.Application.Reports;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("reports")]
public class ReportsController(ReportService reports) : ControllerBase
{
    /// <summary>Productos con más unidades vendidas (R69F).</summary>
    [HttpGet("top-products")]
    [ProducesResponseType<IReadOnlyList<TopProductResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<TopProductResponse>>> TopProducts(
        [FromQuery] TopProductsQuery query,
        CancellationToken cancellationToken)
    {
        var products = await reports.TopProductsAsync(query, cancellationToken);

        if (products is null)
        {
            ModelState.AddModelError(nameof(TopProductsQuery.Top), "La cantidad supera el máximo configurado.");
            return ValidationProblem(ModelState);
        }

        return Ok(products);
    }

    /// <summary>Órdenes y total vendido por vendedor (R70F).</summary>
    [HttpGet("sales-by-employee")]
    [ProducesResponseType<IReadOnlyList<EmployeeSalesResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<EmployeeSalesResponse>>> SalesByEmployee(
        [FromQuery] SalesPeriodQuery query,
        CancellationToken cancellationToken) =>
        Ok(await reports.SalesByEmployeeAsync(query, cancellationToken));
}
