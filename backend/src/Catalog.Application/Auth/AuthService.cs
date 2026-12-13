using System.Globalization;
using Catalog.Application.Audit;

namespace Catalog.Application.Auth;

/// <summary>Inicio de sesión del administrador (R01F).</summary>
public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher hasher,
    ITokenIssuer tokens,
    DecoyPasswordHash decoy,
    IAuditTrail audit)
{
    /// <summary>Devuelve el token, o null si el usuario o la contraseña no son válidos.</summary>
    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByUserNameAsync(request.UserName, cancellationToken);
        if (user is null)
        {
            // Mismo trabajo que con un usuario existente, para no revelar cuáles existen (diseño D6).
            hasher.Verify(decoy.Value, request.Password);
            await RecordAsync(request.UserName, null, cancellationToken);
            return null;
        }

        var response = hasher.Verify(user.PasswordHash, request.Password)
            ? tokens.Issue(user).ToResponse()
            : null;

        await RecordAsync(request.UserName, response is null ? null : user.UserId, cancellationToken);
        return response;
    }

    /// <summary>Cada intento deja su evento, sin la contraseña (R23F).</summary>
    private Task RecordAsync(string userName, int? userId, CancellationToken cancellationToken) =>
        audit.RecordAsync(
            new AuditDraft(AuditActions.Login, AuditEntities.Session)
            {
                EntityId = userId?.ToString(CultureInfo.InvariantCulture) ?? userName,
                UserId = userId,
                UserName = userName,
                Failure = userId is null ? "Usuario o contraseña inválidos." : null,
            },
            cancellationToken);
}
