using System.ComponentModel.DataAnnotations;
using Catalog.Application.Categories;
using Catalog.Application.Validation;
using Catalog.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
public class CategoriesController(CategoryService categories) : ControllerBase
{
    /// <summary>Crea una categoría (R02F). <c>/Category</c> es la ruta del enunciado (R40F).</summary>
    [HttpPost("categories")]
    [HttpPost("Category")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CategoryResponse>> Create(
        CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var category = await categories.CreateAsync(request, cancellationToken);

        return category is null
            ? DuplicateName()
            : StatusCode(StatusCodes.Status201Created, category);
    }

    /// <summary>Lista las categorías (R03F).</summary>
    [HttpGet("categories")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await categories.ListAsync(this.WantsFreshData(), cancellationToken));

    /// <summary>Reemplaza nombre, descripción e imagen (R37F) si la versión sigue vigente (R39F).</summary>
    [HttpPut("categories/{id}")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CategoryResponse>> Update(
        int id,
        UpdateCategoryRequest request,
        [FromQuery, StringLength(AuditLog.ReasonMaxLength), NoNullCharacter] string? reason,
        CancellationToken cancellationToken)
    {
        var result = await categories.UpdateAsync(id, request, reason, cancellationToken);

        return result.Status switch
        {
            CategoryWriteStatus.NotFound => CategoryNotFound(),
            CategoryWriteStatus.DuplicateName => DuplicateName(),
            CategoryWriteStatus.StaleVersion => this.StaleData(),
            _ => result.Category!,
        };
    }

    /// <summary>Elimina una categoría sin productos (R38F), con motivo (R25F).</summary>
    [HttpDelete("categories/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        int id,
        [FromQuery, Required, StringLength(AuditLog.ReasonMaxLength), NoNullCharacter] string reason,
        CancellationToken cancellationToken) =>
        await categories.DeleteAsync(id, reason, cancellationToken) switch
        {
            CategoryDeleteStatus.Deleted => NoContent(),
            CategoryDeleteStatus.HasProducts => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "La categoría tiene productos y no se puede eliminar."),
            _ => CategoryNotFound(),
        };

    private ObjectResult CategoryNotFound() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "La categoría no existe.");

    private ObjectResult DuplicateName() =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: "Ya existe una categoría con ese nombre.");
}
