using System.Text;
using Microsoft.Extensions.Options;

namespace Catalog.Application.Options;

public class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        var errors = PositiveValues.Check(
            JwtOptions.SectionName,
            (nameof(options.ExpirationMinutes), options.ExpirationMinutes))
            .ToList();

        // Los mensajes nombran el parámetro y nunca su valor (R30NF).
        if (Encoding.UTF8.GetByteCount(options.SigningKey ?? string.Empty) < JwtOptions.MinSigningKeyBytes)
        {
            errors.Add($"Jwt:SigningKey es obligatorio y debe tener al menos {JwtOptions.MinSigningKeyBytes} bytes " +
                "(variable de entorno Jwt__SigningKey).");
        }

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            errors.Add("Jwt:Issuer es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            errors.Add("Jwt:Audience es obligatorio.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
