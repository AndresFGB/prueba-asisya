namespace Catalog.Application.Options;

/// <summary>
/// Credenciales con las que se siembra el administrador. Sección <c>Admin</c>; llegan solo por
/// variable de entorno o User Secrets (R08NF).
/// </summary>
public class AdminOptions
{
    public const string SectionName = "Admin";

    public const int MinPasswordLength = 8;

    public string UserName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
