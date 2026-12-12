using Catalog.Application.Auth;
using Catalog.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Catalog.Application.Options;

public class AdminOptionsValidator : IValidateOptions<AdminOptions>
{
    public ValidateOptionsResult Validate(string? name, AdminOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.UserName) || options.UserName.Length > User.UserNameMaxLength)
        {
            errors.Add($"Admin:UserName es obligatorio y admite hasta {User.UserNameMaxLength} caracteres " +
                "(variable de entorno Admin__UserName).");
        }

        var length = options.Password?.Length ?? 0;
        if (length < AdminOptions.MinPasswordLength || length > LoginRequest.PasswordMaxLength)
        {
            errors.Add($"Admin:Password debe tener entre {AdminOptions.MinPasswordLength} y " +
                $"{LoginRequest.PasswordMaxLength} caracteres (variable de entorno Admin__Password).");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
