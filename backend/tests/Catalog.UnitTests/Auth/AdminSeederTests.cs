using Catalog.Application.Auth;
using Catalog.Application.Options;
using Catalog.Domain.Entities;
using Moq;

namespace Catalog.UnitTests.Auth;

public class AdminSeederTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();

    private AdminSeeder CreateSeeder() => new(
        _users.Object,
        _hasher.Object,
        Microsoft.Extensions.Options.Options.Create(new AdminOptions { UserName = "admin", Password = "clave-de-prueba" }));

    [Fact]
    public async Task Creates_the_admin_storing_only_the_hash()
    {
        User? saved = null;
        _hasher.Setup(h => h.Hash("clave-de-prueba")).Returns("hash");
        _users.Setup(u => u.TryAddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, _) => saved = user)
            .ReturnsAsync(true);

        Assert.True(await CreateSeeder().SeedAsync(CancellationToken.None));

        Assert.NotNull(saved);
        Assert.Equal("admin", saved.UserName);
        Assert.Equal("hash", saved.PasswordHash);
    }

    [Fact]
    public async Task Does_nothing_when_a_user_already_exists()
    {
        _users.Setup(u => u.AnyAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);

        Assert.False(await CreateSeeder().SeedAsync(CancellationToken.None));

        _users.Verify(u => u.TryAddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
