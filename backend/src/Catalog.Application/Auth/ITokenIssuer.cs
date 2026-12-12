using Catalog.Domain.Entities;

namespace Catalog.Application.Auth;

public interface ITokenIssuer
{
    AccessToken Issue(User user);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
