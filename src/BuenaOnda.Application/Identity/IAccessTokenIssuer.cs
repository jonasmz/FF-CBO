namespace BuenaOnda.Application.Identity;

/// <summary>
/// Emisión de access tokens.
/// </summary>
public interface IAccessTokenIssuer
{
    AccessToken Issue(AuthenticatedUser user);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

/// <summary>
/// Nombres de los datos que lleva el access token.
/// </summary>
public static class AccessTokenClaims
{
    public const string UserId = "sub";
    public const string Email = "email";
    public const string Role = "role";
    public const string TokenId = "jti";
}
