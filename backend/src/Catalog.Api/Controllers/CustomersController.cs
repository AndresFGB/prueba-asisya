using Catalog.Application.Common;
using Catalog.Application.Customers;
using Catalog.Application.Products;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("customers")]
public class CustomersController(CustomerService customers) : ControllerBase
{
    /// <summary>Crea un cliente (R59F).</summary>
    [HttpPost]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CustomerResponse>> Create(
        CustomerRequest request,
        CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await customers.CreateAsync(request, cancellationToken));

    /// <summary>Listado paginado con búsqueda por nombre.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<CustomerResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<CustomerResponse>>> List(
        [FromQuery] NamedPageQuery query,
        CancellationToken cancellationToken)
    {
        var page = await customers.ListAsync(query, cancellationToken);

        if (page is null)
        {
            ModelState.AddModelError(
                nameof(NamedPageQuery.PageSize),
                "El tamaño de página supera el máximo configurado.");
            return ValidationProblem(ModelState);
        }

        return page;
    }

    /// <summary>Reemplaza los datos del cliente.</summary>
    [HttpPut("{id}")]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> Update(
        int id,
        CustomerRequest request,
        CancellationToken cancellationToken)
    {
        var customer = await customers.UpdateAsync(id, request, cancellationToken);

        return customer is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "El cliente no existe.")
            : customer;
    }
}
