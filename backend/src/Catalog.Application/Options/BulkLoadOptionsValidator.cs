using Microsoft.Extensions.Options;

namespace Catalog.Application.Options;

public class BulkLoadOptionsValidator : IValidateOptions<BulkLoadOptions>
{
    public ValidateOptionsResult Validate(string? name, BulkLoadOptions options)
    {
        var errors = PositiveValues.Check(
            BulkLoadOptions.SectionName,
            (nameof(options.MaxProducts), options.MaxProducts),
            (nameof(options.BatchSize), options.BatchSize),
            (nameof(options.MaxErrors), options.MaxErrors),
            (nameof(options.PollIntervalMilliseconds), options.PollIntervalMilliseconds),
            (nameof(options.LeaseSeconds), options.LeaseSeconds))
            .ToList();
        if (string.IsNullOrWhiteSpace(options.ImportDirectory))
        {
            errors.Add($"{BulkLoadOptions.SectionName}:{nameof(options.ImportDirectory)} es obligatorio.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
