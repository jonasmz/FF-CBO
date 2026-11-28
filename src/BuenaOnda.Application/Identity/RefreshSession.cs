using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Renueva la sesión: cambia un refresh token por credenciales nuevas.
/// </summary>
public sealed class RefreshSession(
    IIdentityService identity,
    IAccessTokenIssuer accessTokens,
    IRefreshTokenGenerator refreshTokenGenerator,
    IRefreshTokenRepository refreshTokens,
    RefreshTokenPolicy policy,
    TimeProvider timeProvider,
    IUnitOfWork unitOfWork)
{
    public Task<Result<SessionTokens>> ExecuteAsync(
        string refreshToken,
        ClientInfo client,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SessionTokens>(
            async token =>
            {
                var current = await refreshTokens.FindForUpdateAsync(
                    refreshTokenGenerator.Hash(refreshToken), token);

                if (current is null)
                {
                    return IdentityErrors.InvalidRefreshToken;
                }

                var now = timeProvider.GetUtcNow();
                var user = current.IsActive(now)
                    ? await identity.FindActiveAsync(current.UserId, token)
                    : null;

                if (user is null)
                {
                    // Un token ya usado puede estar en manos ajenas: se cierra toda la sesión. Lo mismo si
                    // venció o el usuario está inactivo.
                    await refreshTokens.RevokeFamilyAsync(current.FamilyId, now, token);
                    return IdentityErrors.InvalidRefreshToken;
                }

                var secret = refreshTokenGenerator.Generate();
                var replacement = current.Rotate(secret.Hash, now, policy.Lifetime, client);
                refreshTokens.Add(replacement);

                return new SessionTokens(
                    accessTokens.Issue(user),
                    new IssuedRefreshToken(secret.Value, replacement.ExpiresAt));
            },
            // La revocación de la familia debe conservarse aunque se rechace la solicitud.
            commitFailureWhen: error => error == IdentityErrors.InvalidRefreshToken,
            cancellationToken);
}
