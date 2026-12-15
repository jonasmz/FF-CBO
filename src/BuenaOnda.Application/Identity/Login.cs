using BuenaOnda.Application.Audit;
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
    IAuditWriter audit,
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
                var attempt = await identity.AuthenticateAsync(email, password, token);

                if (attempt.User is not { } user)
                {
                    // Con una cuenta registrada, el evento la identifica; nunca guarda lo que se escribió.
                    audit.Write(attempt.AttemptedUserId is { } attempted
                        ? IdentityAudit.OnUser(IdentityAudit.LoginFailed, attempted) with
                        {
                            Actor = AuditActor.User(attempted),
                        }
                        : new AuditEntry(IdentityAudit.LoginFailed, IdentityAudit.UserEntity)
                        {
                            Actor = AuditActor.System,
                        });

                    if (attempt.LockedUserId is { } locked)
                    {
                        audit.Write(IdentityAudit.OnUser(IdentityAudit.AccountLocked, locked) with
                        {
                            Actor = AuditActor.System,
                        });
                    }

                    return IdentityErrors.InvalidCredentials;
                }

                var secret = refreshTokenGenerator.Generate();
                var refreshToken = RefreshToken.StartFamily(
                    user.Id, secret.Hash, timeProvider.GetUtcNow(), policy.Lifetime, client);
                refreshTokens.Add(refreshToken);
                audit.Write(IdentityAudit.OnUser(IdentityAudit.LoggedIn, user.Id) with
                {
                    Actor = AuditActor.User(user.Id),
                    Metadata = IdentityAudit.Session(refreshToken),
                });

                return new SessionTokens(
                    accessTokens.Issue(user),
                    new IssuedRefreshToken(secret.Value, refreshToken.ExpiresAt));
            },
            // El intento fallido debe quedar registrado, para el bloqueo de la cuenta y la auditoría.
            commitFailureWhen: error => error == IdentityErrors.InvalidCredentials,
            cancellationToken);
}
