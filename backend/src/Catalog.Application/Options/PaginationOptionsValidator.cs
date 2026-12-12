using Microsoft.Extensions.Options;

namespace Catalog.Application.Options;

public class PaginationOptionsValidator : IValidateOptions<PaginationOptions>
{
    public ValidateOptionsResult Validate(string? name, PaginationOptions options)
    {
        var errors = PositiveValues.Check(
            PaginationOptions.SectionName,
            (nameof(options.DefaultPageSize), options.DefaultPageSize),
            (nameof(options.MaxPageSize), options.MaxPageSize))
            .ToList();

        if (options.DefaultPageSize > options.MaxPageSize)
        {
            errors.Add(
                $"{PaginationOptions.SectionName}:{nameof(options.DefaultPageSize)} ({options.DefaultPageSize}) " +
                $"no puede ser mayor que {nameof(options.MaxPageSize)} ({options.MaxPageSize}).");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
