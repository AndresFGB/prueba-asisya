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

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
