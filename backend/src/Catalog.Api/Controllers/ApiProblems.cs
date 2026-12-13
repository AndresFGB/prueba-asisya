using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Catalog.Api.Controllers;

internal static class ApiProblems
{
    /// <summary>Distingue este 409 del de un nombre repetido (R51F).</summary>
    public const string StaleDataType = "urn:catalog:stale-data";

    public static ObjectResult StaleData(this ControllerBase controller) =>
        controller.Problem(
            type: StaleDataType,
            statusCode: StatusCodes.Status409Conflict,
            title: "El registro cambió desde que lo consultó. Recargue los datos y vuelva a intentarlo.");

    /// <summary>
    /// <c>Cache-Control: no-cache</c> salta la caché (R51F). Solo con sesión: un anónimo no puede
    /// cargar la base de datos a voluntad.
    /// </summary>
    public static bool WantsFreshData(this ControllerBase controller) =>
        controller.User.Identity?.IsAuthenticated == true
        && CacheControlHeaderValue.TryParse(controller.Request.Headers.CacheControl.ToString(), out var header)
        && header.NoCache;
}
