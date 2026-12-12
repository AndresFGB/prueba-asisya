using Catalog.Application.Categories;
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
            ? Problem(statusCode: StatusCodes.Status409Conflict, title: "Ya existe una categoría con ese nombre.")
            : StatusCode(StatusCodes.Status201Created, category);
    }

    /// <summary>Lista las categorías (R03F).</summary>
    [HttpGet("categories")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await categories.ListAsync(cancellationToken));
}
