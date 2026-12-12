namespace Catalog.Domain.Entities;

/// <summary>
/// Administrador que opera el sistema (ED-03, R06I). Tabla Users.
/// </summary>
public class User
{
    public const int UserNameMaxLength = 50;

    public int UserId { get; set; }

    /// <summary>Nombre único; obligatorio, hasta 50 caracteres.</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>Hash con sal de la contraseña; nunca la contraseña en claro (R09NF).</summary>
    public string PasswordHash { get; set; } = string.Empty;
}
