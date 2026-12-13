using System.Text;
using Catalog.Api.Authentication;
using Catalog.IntegrationTests.Infrastructure;

namespace Catalog.IntegrationTests.Security;

/// <summary>Hash con sal de la contraseña (R09NF). No usa base de datos.</summary>
public class PasswordHasherTests
{
    private readonly IdentityPasswordHasher _hasher = new();
    private readonly string _password = TestSecrets.NewSecret();

    [Fact]
    public void Same_password_gets_a_different_salt_each_time() =>
        Assert.NotEqual(_hasher.Hash(_password), _hasher.Hash(_password));

    [Fact]
    public void Verify_accepts_only_the_right_password()
    {
        var hash = _hasher.Hash(_password);

        Assert.True(_hasher.Verify(hash, _password));
        Assert.False(_hasher.Verify(hash, TestSecrets.NewSecret()));
    }

    [Fact]
    public void Hash_uses_the_identity_format_without_the_password()
    {
        var bytes = Convert.FromBase64String(_hasher.Hash(_password));

        // 0x01 marca el formato 3 de Identity: PBKDF2 con sal aleatoria.
        Assert.Equal(0x01, bytes[0]);
        Assert.Equal(-1, bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(_password)));
    }
}
