using Microsoft.Extensions.Options;

namespace Catalog.Application.Options;

public class SpaCorsOptionsValidator : IValidateOptions<SpaCorsOptions>
{
    public ValidateOptionsResult Validate(string? name, SpaCorsOptions options)
    {
        var origin = options.SpaOrigin;
        if (string.IsNullOrEmpty(origin))
        {
            return ValidateOptionsResult.Success;
        }

        // Un origen es exactamente esquema://host[:puerto], sin comodines ni barra final.
        var valid = Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && !origin.Contains('*', StringComparison.Ordinal)
            && string.Equals(uri.GetLeftPart(UriPartial.Authority), origin, StringComparison.OrdinalIgnoreCase);

        return valid
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Cors:SpaOrigin debe ser un origen http o https sin ruta, como http://localhost:5173.");
    }
}
