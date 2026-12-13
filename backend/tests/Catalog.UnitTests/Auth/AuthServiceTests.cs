using Catalog.Application.Auth;
using Catalog.Domain.Entities;
using Catalog.UnitTests.Audit;
using Moq;

namespace Catalog.UnitTests.Auth;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenIssuer> _tokens = new();
    private readonly FakeAuditTrail _audit = new();
    private readonly User _admin = new() { UserId = 1, UserName = "admin", PasswordHash = "hash" };

    private AuthService CreateService(DecoyPasswordHash? decoy = null) =>
        new(_users.Object, _hasher.Object, _tokens.Object, decoy ?? new DecoyPasswordHash(_hasher.Object), _audit);

    private static LoginRequest Request(string userName = "admin") => new() { UserName = userName, Password = "clave" };

    [Fact]
    public async Task Valid_credentials_return_the_issued_token()
    {
        var expiresAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        _users.Setup(u => u.FindByUserNameAsync("admin", It.IsAny<CancellationToken>())).ReturnsAsync(_admin);
        _hasher.Setup(h => h.Verify("hash", "clave")).Returns(true);
        _tokens.Setup(t => t.Issue(_admin)).Returns(new AccessToken("token", expiresAt));

        var response = await CreateService().LoginAsync(Request(), CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal("token", response.AccessToken);
        Assert.Equal("Bearer", response.TokenType);
        var draft = Assert.Single(_audit.Drafts);
        Assert.Equal(((int?)1, (string?)null), (draft.UserId, draft.Failure));
        Assert.Equal(expiresAt, response.ExpiresAt);
    }

    [Fact]
    public async Task Wrong_password_returns_nothing_and_issues_no_token()
    {
        _users.Setup(u => u.FindByUserNameAsync("admin", It.IsAny<CancellationToken>())).ReturnsAsync(_admin);
        _hasher.Setup(h => h.Verify("hash", "clave")).Returns(false);

        var response = await CreateService().LoginAsync(Request(), CancellationToken.None);

        Assert.Null(response);
        _tokens.Verify(t => t.Issue(It.IsAny<User>()), Times.Never);
        var draft = Assert.Single(_audit.Drafts);
        Assert.Equal(("IniciarSesión", "admin", (int?)null), (draft.Action, draft.UserName, draft.UserId));
        Assert.NotNull(draft.Failure);
    }

    [Fact]
    public async Task Unknown_user_still_verifies_a_decoy_hash()
    {
        _hasher.Setup(h => h.Hash(string.Empty)).Returns("senuelo");

        var response = await CreateService().LoginAsync(Request("otro"), CancellationToken.None);

        Assert.Null(response);
        _hasher.Verify(h => h.Verify("senuelo", "clave"), Times.Once);
        _tokens.Verify(t => t.Issue(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Decoy_hash_is_computed_once_for_many_unknown_users()
    {
        _hasher.Setup(h => h.Hash(string.Empty)).Returns("senuelo");
        var decoy = new DecoyPasswordHash(_hasher.Object);

        await CreateService(decoy).LoginAsync(Request("otro"), CancellationToken.None);
        await CreateService(decoy).LoginAsync(Request("nadie"), CancellationToken.None);

        _hasher.Verify(h => h.Hash(It.IsAny<string>()), Times.Once);
        _hasher.Verify(h => h.Verify("senuelo", "clave"), Times.Exactly(2));
    }
}
