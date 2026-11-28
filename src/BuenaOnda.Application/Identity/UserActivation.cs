using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Activa y desactiva usuarios. Repetir el estado actual no produce cambios.
/// </summary>
public sealed class UserActivation(
    IUserAdministration users,
    IRefreshTokenRepository refreshTokens,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result> ActivateAsync(UserId id, CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, isActive: true, cancellationToken);

    /// <remarks>Cierra las sesiones del usuario. El último ADMIN activo no se puede desactivar.</remarks>
    public Task<Result> DeactivateAsync(UserId id, CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, isActive: false, cancellationToken);

    private Task<Result> SetActiveAsync(UserId id, bool isActive, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteAsync(
            async token =>
            {
                await users.LockAdministratorsAsync(token);
                var current = await users.FindForUpdateAsync(id, token);

                if (current is null)
                {
                    return IdentityErrors.UserNotFound;
                }

                if (current.IsActive == isActive)
                {
                    return Result.Success();
                }

                if (!isActive
                    && current.IsActiveAdmin
                    && !await users.HasOtherActiveAdminAsync(id, token))
                {
                    return IdentityErrors.LastAdmin;
                }

                await users.SetActiveAsync(id, isActive, token);

                if (!isActive)
                {
                    await refreshTokens.RevokeAllAsync(id, timeProvider.GetUtcNow(), token);
                }

                var eventType = isActive ? IdentityAudit.UserActivated : IdentityAudit.UserDeactivated;
                audit.Write(IdentityAudit.OnUser(eventType, id) with
                {
                    OldValues = new Dictionary<string, object?> { ["isActive"] = current.IsActive },
                    NewValues = new Dictionary<string, object?> { ["isActive"] = isActive },
                });

                return Result.Success();
            },
            cancellationToken);
}
