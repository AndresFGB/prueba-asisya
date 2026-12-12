using Catalog.Application.Auth;
using Catalog.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Catalog.Api.Authentication;

/// <summary>PBKDF2 con sal de ASP.NET Core Identity (R09NF).</summary>
public class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(null!, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(null!, passwordHash, password) != PasswordVerificationResult.Failed;
}
