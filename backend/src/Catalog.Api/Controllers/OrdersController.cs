using Catalog.Application.Orders;
using Catalog.Application.Products;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("orders")]
public class OrdersController(OrderService orders) : ControllerBase
{
    /// <summary>Registra una orden y descuenta las existencias (R64F).</summary>
    [HttpPost]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Create(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await orders.CreateAsync(request, cancellationToken);

        return result.Status == OrderWriteStatus.Saved
            ? CreatedAtAction(nameof(Get), new { id = result.Order!.OrderId }, result.Order)
            : Failure(result);
    }

    /// <summary>Listado paginado con filtros (R65F).</summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<OrderSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<OrderSummaryResponse>>> List(
        [FromQuery] OrderListQuery query,
        CancellationToken cancellationToken)
    {
        var page = await orders.ListAsync(query, cancellationToken);

        if (page is null)
        {
            ModelState.AddModelError(
                nameof(OrderListQuery.PageSize),
                "El tamaño de página supera el máximo configurado.");
            return ValidationProblem(ModelState);
        }

        return page;
    }

    /// <summary>Orden completa con su total (R66F).</summary>
    [HttpGet("{id}")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var order = await orders.GetAsync(id, cancellationToken);

        return order is null ? Failure(new(OrderWriteStatus.OrderNotFound)) : order;
    }

    /// <summary>Despacha una orden pendiente (R67F).</summary>
    [HttpPost("{id}/ship")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Ship(
        int id,
        ShipOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await orders.ShipAsync(id, request, cancellationToken);

        return result.Status == OrderWriteStatus.Saved ? result.Order! : Failure(result);
    }

    /// <summary>Cancela una orden pendiente y devuelve sus existencias (R68F).</summary>
    [HttpPost("{id}/cancel")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Cancel(int id, CancellationToken cancellationToken)
    {
        var result = await orders.CancelAsync(id, cancellationToken);

        return result.Status == OrderWriteStatus.Saved ? result.Order! : Failure(result);
    }

    private ActionResult Failure(OrderWriteResult result) => result.Status switch
    {
        OrderWriteStatus.OrderNotFound =>
            Problem(statusCode: StatusCodes.Status404NotFound, title: "La orden no existe."),
        OrderWriteStatus.CustomerNotFound =>
            Invalid(nameof(CreateOrderRequest.CustomerId), "El cliente indicado no existe."),
        OrderWriteStatus.EmployeeNotFound =>
            Invalid(nameof(CreateOrderRequest.EmployeeId), "El vendedor indicado no existe."),
        OrderWriteStatus.ProductNotFound =>
            Invalid(nameof(CreateOrderRequest.Lines), $"El producto {result.ProductId} no existe."),
        OrderWriteStatus.ShipperNotFound =>
            Invalid(nameof(ShipOrderRequest.ShipperId), "La transportadora indicada no existe."),
        OrderWriteStatus.ProductDiscontinued => Refused($"El producto {result.ProductId} está descontinuado."),
        OrderWriteStatus.InsufficientStock =>
            Refused($"No hay existencias suficientes del producto {result.ProductId}."),
        OrderWriteStatus.StockOverflow =>
            Refused("No se puede cancelar: las existencias superarían el máximo permitido."),
        _ => Refused("La orden ya no está pendiente."),
    };

    private ActionResult Invalid(string field, string message)
    {
        ModelState.AddModelError(field, message);
        return ValidationProblem(ModelState);
    }

    private ObjectResult Refused(string title) => Problem(statusCode: StatusCodes.Status409Conflict, title: title);
}
