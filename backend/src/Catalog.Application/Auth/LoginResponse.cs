namespace Catalog.Application.Auth;

public sealed class LoginResponse
{
    public required string AccessToken { get; init; }

    public string TokenType { get; init; } = "Bearer";

    public required DateTimeOffset ExpiresAt { get; init; }
}
