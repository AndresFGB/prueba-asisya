using System.ComponentModel.DataAnnotations;
using Catalog.Application.Products;
using Catalog.Application.Validation;
using Catalog.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("products")]
public class ProductsController(ProductService products, ProductExportService export) : ControllerBase
{
    /// <summary>Crea un producto (R04F).</summary>
    [HttpPost]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductResponse>> Create(
        ProductRequest request,
        CancellationToken cancellationToken)
    {
        var result = await products.CreateAsync(request, cancellationToken);

        return result.Status switch
        {
            ProductWriteStatus.CategoryNotFound => CategoryNotFound(),
            ProductWriteStatus.SupplierNotFound => SupplierNotFound(),
            _ => CreatedAtAction(nameof(Get), new { id = result.Product!.ProductId }, result.Product),
        };
    }

    /// <summary>Listado paginado con filtros, búsqueda y orden (R07F–R10F, R36F).</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<PagedResponse<ProductResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<ProductResponse>>> List(
        [FromQuery] ProductListQuery query,
        CancellationToken cancellationToken)
    {
        var page = await products.ListAsync(query, cancellationToken);

        if (page is null)
        {
            ModelState.AddModelError(
                nameof(ProductListQuery.PageSize),
                "El tamaño de página supera el máximo configurado.");
            return ValidationProblem(ModelState);
        }

        return page;
    }

    /// <summary>CSV de todos los productos con los filtros y el orden del listado, en flujo (R35F).</summary>
    [HttpGet("export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task Export([FromQuery] ProductListQuery query, CancellationToken cancellationToken)
    {
        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers.ContentDisposition = "attachment; filename=\"productos.csv\"";
        await export.WriteAsync(query, Response.Body, cancellationToken);
    }

    /// <summary>Detalle del producto con la imagen de su categoría (R11F).</summary>
    [HttpGet("{id}")]
    [AllowAnonymous]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var product = await products.GetAsync(id, this.WantsFreshData(), cancellationToken);

        return product is null ? ProductNotFound() : product;
    }

    /// <summary>Reemplaza los datos editables del producto (R12F) si su versión sigue vigente (R39F).</summary>
    [HttpPut("{id}")]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductResponse>> Update(
        int id,
        UpdateProductRequest request,
        [FromQuery, StringLength(AuditLog.ReasonMaxLength), NoNullCharacter] string? reason,
        CancellationToken cancellationToken)
    {
        var result = await products.UpdateAsync(id, request, reason, cancellationToken);

        return result.Status switch
        {
            ProductWriteStatus.ProductNotFound => ProductNotFound(),
            ProductWriteStatus.CategoryNotFound => CategoryNotFound(),
            ProductWriteStatus.SupplierNotFound => SupplierNotFound(),
            ProductWriteStatus.StaleVersion => this.StaleData(),
            _ => result.Product!,
        };
    }

    /// <summary>Elimina el producto (R13F), con motivo (R25F), salvo que tenga ventas (R72F).</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        int id,
        [FromQuery, Required, StringLength(AuditLog.ReasonMaxLength), NoNullCharacter] string reason,
        CancellationToken cancellationToken) =>
        await products.DeleteAsync(id, reason, cancellationToken) switch
        {
            ProductDeleteStatus.Deleted => NoContent(),
            ProductDeleteStatus.HasSales => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "El producto tiene ventas y no se puede eliminar; márquelo como descontinuado."),
            _ => ProductNotFound(),
        };

    private ObjectResult ProductNotFound() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "El producto no existe.");

    private ActionResult SupplierNotFound()
    {
        ModelState.AddModelError(nameof(ProductRequest.SupplierId), "El proveedor indicado no existe.");
        return ValidationProblem(ModelState);
    }

    private ActionResult CategoryNotFound()
    {
        ModelState.AddModelError(nameof(ProductRequest.CategoryId), "La categoría indicada no existe.");
        return ValidationProblem(ModelState);
    }
}
