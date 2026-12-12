namespace Catalog.Application.Auth;

public static class LoginMappings
{
    public static LoginResponse ToResponse(this AccessToken token) =>
        new() { AccessToken = token.Value, ExpiresAt = token.ExpiresAt };
}
