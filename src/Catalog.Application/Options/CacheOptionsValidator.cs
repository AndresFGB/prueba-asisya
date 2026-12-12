using Microsoft.Extensions.Options;

namespace Catalog.Application.Options;

public class CacheOptionsValidator : IValidateOptions<CacheOptions>
{
    public ValidateOptionsResult Validate(string? name, CacheOptions options)
    {
        var errors = PositiveValues.Check(
            CacheOptions.SectionName,
            (nameof(options.DurationSeconds), options.DurationSeconds))
            .ToList();

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
