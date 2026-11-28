using System.Globalization;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BuenaOnda.Infrastructure.Identity;

internal sealed class JwtAccessTokenIssuer(IOptions<JwtOptions> options, TimeProvider timeProvider)
    : IAccessTokenIssuer
{
    private readonly JsonWebTokenHandler _handler = new();

    public AccessToken Issue(AuthenticatedUser user)
    {
        var settings = options.Value;
        // El token guarda segundos enteros: así el vencimiento informado coincide con el real.
        var issuedAt = DateTimeOffset.FromUnixTimeSeconds(timeProvider.GetUtcNow().ToUnixTimeSeconds());
        var expiresAt = issuedAt.AddMinutes(settings.AccessTokenMinutes);

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = issuedAt.UtcDateTime,
            NotBefore = issuedAt.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(settings.CreateSecurityKey(), JwtOptions.Algorithm),
            Claims = new Dictionary<string, object>
            {
                [AccessTokenClaims.UserId] = user.Id.Value.ToString(CultureInfo.InvariantCulture),
                [AccessTokenClaims.Email] = user.Email,
                [AccessTokenClaims.Role] = user.Role.ToCode(),
                [AccessTokenClaims.TokenId] = Guid.NewGuid().ToString(),
            },
        });

        return new AccessToken(token, expiresAt);
    }
}
