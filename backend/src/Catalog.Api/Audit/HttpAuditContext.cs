using System.Globalization;
using System.Security.Claims;
using Catalog.Application.Audit;
using Catalog.Application.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Catalog.Api.Audit;

/// <summary>Quién y desde dónde, leídos de la petición (R22F, diseño D2).</summary>
public sealed class HttpAuditContext(IHttpContextAccessor accessor, IOptions<BulkLoadOptions> bulkLoad)
    : IAuditContext
{
    public int? UserId =>
        int.TryParse(Claim(JwtRegisteredClaimNames.Sub), CultureInfo.InvariantCulture, out var id) ? id : null;

    public string UserName => Claim(JwtRegisteredClaimNames.UniqueName) ?? string.Empty;

    // Ya reenviada por Nginx (UseForwardedHeaders).
    public string IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? string.Empty;

    public string UserAgent => accessor.HttpContext?.Request.Headers.UserAgent.ToString() ?? string.Empty;

    public string CorrelationId => accessor.HttpContext?.TraceIdentifier ?? string.Empty;

    public string Instance => string.IsNullOrEmpty(bulkLoad.Value.ReplicaName)
        ? Environment.MachineName
        : bulkLoad.Value.ReplicaName;

    private string? Claim(string type) => accessor.HttpContext?.User.FindFirstValue(type);
}
