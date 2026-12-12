namespace Catalog.Application.Auth;

/// <summary>Inicio de sesión del administrador (R01F).</summary>
public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher hasher,
    ITokenIssuer tokens,
    DecoyPasswordHash decoy)
{
    /// <summary>Devuelve el token, o null si el usuario o la contraseña no son válidos.</summary>
    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByUserNameAsync(request.UserName, cancellationToken);
        if (user is null)
        {
            // Mismo trabajo que con un usuario existente, para no revelar cuáles existen (diseño D6).
            hasher.Verify(decoy.Value, request.Password);
            return null;
        }

        return hasher.Verify(user.PasswordHash, request.Password)
            ? tokens.Issue(user).ToResponse()
            : null;
    }
}
