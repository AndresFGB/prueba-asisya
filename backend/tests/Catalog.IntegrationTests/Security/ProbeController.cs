using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.IntegrationTests.Security;

/// <summary>
/// Controlador solo de pruebas. <see cref="Write"/> no declara nada sobre autorización: comprueba
/// que un endpoint nuevo nace protegido (R05NF).
/// </summary>
[ApiController]
[Route("probe")]
public class ProbeController(ProbeState state) : ControllerBase
{
    [HttpPost]
    public IActionResult Write()
    {
        state.Writes++;
        return Ok();
    }

    [HttpGet("fail")]
    [AllowAnonymous]
    public IActionResult Fail() => throw new InvalidOperationException(state.FailureMessage);
}

public class ProbeState
{
    public int Writes { get; set; }

    public string FailureMessage { get; set; } = string.Empty;
}
