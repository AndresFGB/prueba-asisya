namespace Catalog.Application.Auth;

/// <summary>Hash con sal de contraseñas (R09NF).</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);
}
