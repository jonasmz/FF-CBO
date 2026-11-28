using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// El usuario actual cambia su contraseña; se cierran todas sus sesiones.
/// </summary>
public sealed class ChangePassword(
    IIdentityService identity,
    IRefreshTokenRepository refreshTokens,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result> ExecuteAsync(
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId
            ?? throw new InvalidOperationException("Cambiar la contraseña requiere un usuario autenticado.");

        return unitOfWork.ExecuteAsync(
            async ct =>
            {
                var change = await identity.ChangePasswordAsync(userId, currentPassword, newPassword, ct);

                if (change.Result.IsFailure)
                {
                    if (change.Result.Error == IdentityErrors.WrongCurrentPassword)
                    {
                        audit.Write(IdentityAudit.OnUser(IdentityAudit.PasswordChangeFailed, userId));
                    }

                    if (change.LockedAccount)
                    {
                        audit.Write(IdentityAudit.OnUser(IdentityAudit.AccountLocked, userId) with
                        {
                            Actor = AuditActor.System,
                        });
                    }

                    return change.Result;
                }

                await refreshTokens.RevokeAllAsync(userId, timeProvider.GetUtcNow(), ct);
                audit.Write(IdentityAudit.OnUser(IdentityAudit.PasswordChanged, userId));
                return change.Result;
            },
            // El intento con una contraseña actual errónea cuenta para el bloqueo de la cuenta.
            commitFailureWhen: error => error == IdentityErrors.WrongCurrentPassword,
            cancellationToken);
    }
}
