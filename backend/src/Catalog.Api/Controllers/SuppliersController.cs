using Catalog.Application.Common;
using Catalog.Application.Products;
using Catalog.Application.Suppliers;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("suppliers")]
public class SuppliersController(SupplierService suppliers) : ControllerBase
{
    /// <summary>Crea un proveedor (R54F).</summary>
    [HttpPost]
    [ProducesResponseType<SupplierResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SupplierResponse>> Create(
        SupplierRequest request,
        CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await suppliers.CreateAsync(request, cancellationToken));

    /// <summary>Listado paginado con búsqueda por nombre.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<SupplierResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<SupplierResponse>>> List(
        [FromQuery] NamedPageQuery query,
        CancellationToken cancellationToken)
    {
        var page = await suppliers.ListAsync(query, cancellationToken);

        if (page is null)
        {
            ModelState.AddModelError(
                nameof(NamedPageQuery.PageSize),
                "El tamaño de página supera el máximo configurado.");
            return ValidationProblem(ModelState);
        }

        return page;
    }

    /// <summary>Reemplaza los datos del proveedor.</summary>
    [HttpPut("{id}")]
    [ProducesResponseType<SupplierResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupplierResponse>> Update(
        int id,
        SupplierRequest request,
        CancellationToken cancellationToken)
    {
        var supplier = await suppliers.UpdateAsync(id, request, cancellationToken);

        return supplier is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "El proveedor no existe.")
            : supplier;
    }
}
