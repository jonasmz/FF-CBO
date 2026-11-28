using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Inicio de sesión con correo y contraseña.
/// </summary>
public sealed class Login(
    IIdentityService identity,
    IAccessTokenIssuer accessTokens,
    IRefreshTokenGenerator refreshTokenGenerator,
    IRefreshTokenRepository refreshTokens,
    RefreshTokenPolicy policy,
    TimeProvider timeProvider,
    IUnitOfWork unitOfWork)
{
    public Task<Result<SessionTokens>> ExecuteAsync(
        string email,
        string password,
        ClientInfo client,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SessionTokens>(
            async token =>
            {
                var user = await identity.AuthenticateAsync(email, password, token);

                if (user is null)
                {
                    return IdentityErrors.InvalidCredentials;
                }

                var secret = refreshTokenGenerator.Generate();
                var refreshToken = RefreshToken.StartFamily(
                    user.Id, secret.Hash, timeProvider.GetUtcNow(), policy.Lifetime, client);
                refreshTokens.Add(refreshToken);

                return new SessionTokens(
                    accessTokens.Issue(user),
                    new IssuedRefreshToken(secret.Value, refreshToken.ExpiresAt));
            },
            // El intento fallido debe quedar registrado para el bloqueo de la cuenta.
            commitFailureWhen: error => error == IdentityErrors.InvalidCredentials,
            cancellationToken);
}
