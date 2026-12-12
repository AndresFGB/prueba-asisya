using System.ComponentModel.DataAnnotations;
using Catalog.Application.Validation;
using Catalog.Domain.Entities;

namespace Catalog.Application.Auth;

/// <summary>Cuerpo de <c>POST /auth/login</c>. Clase y no record: su texto no expone la contraseña (R30NF).</summary>
public sealed class LoginRequest
{
    public const int PasswordMaxLength = 128;

    [Required]
    [StringLength(User.UserNameMaxLength)]
    [NoNullCharacter]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [StringLength(PasswordMaxLength)]
    public string Password { get; set; } = string.Empty;
}
