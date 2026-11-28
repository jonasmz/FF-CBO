using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Define una contraseña nueva con el token del enlace de recuperación y cierra todas las sesiones.
/// </summary>
public sealed class ResetPassword(
    IIdentityService identity,
    IRefreshTokenRepository refreshTokens,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result> ExecuteAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync(
            async ct =>
            {
                var reset = await identity.ResetPasswordAsync(email, token, newPassword, ct);

                if (reset.IsFailure)
                {
                    return reset.Error;
                }

                await refreshTokens.RevokeAllAsync(reset.Value, timeProvider.GetUtcNow(), ct);
                // La solicitud es anónima: el enlace identifica al usuario.
                audit.Write(IdentityAudit.OnUser(IdentityAudit.PasswordReset, reset.Value) with
                {
                    Actor = AuditActor.User(reset.Value),
                });
                return Result.Success();
            },
            cancellationToken);
}
