using Catalog.Application.Employees;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("employees")]
public class EmployeesController(EmployeeService employees) : ControllerBase
{
    /// <summary>Lista empleados (R62F).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<EmployeeResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EmployeeResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await employees.ListAsync(cancellationToken));
}
