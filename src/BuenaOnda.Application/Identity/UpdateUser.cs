using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Cambia el correo, el rol o la contraseña de un usuario. Un cambio de rol o de contraseña cierra sus
/// sesiones.
/// </summary>
public sealed class UpdateUser(
    IUserAdministration users,
    IRefreshTokenRepository refreshTokens,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<UserAccount>> ExecuteAsync(
        UserId id,
        string email,
        Role role,
        string version,
        string? password = null,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<UserAccount>(
            async token =>
            {
                await users.LockAdministratorsAsync(token);
                var current = await users.FindForUpdateAsync(id, token);

                if (current is null)
                {
                    return IdentityErrors.UserNotFound;
                }

                if (current.Version != version)
                {
                    return IdentityErrors.UserModified;
                }

                if (current.IsActiveAdmin
                    && role != Role.Admin
                    && !await users.HasOtherActiveAdminAsync(id, token))
                {
                    return IdentityErrors.LastAdmin;
                }

                var updated = await users.UpdateAsync(id, email, role, token);

                if (updated.IsFailure)
                {
                    return updated;
                }

                if (password is not null)
                {
                    var set = await users.SetPasswordAsync(id, password, token);

                    if (set.IsFailure)
                    {
                        return set.Error;
                    }

                    audit.Write(IdentityAudit.OnUser(IdentityAudit.PasswordSetByAdmin, id));
                }

                if (role != current.Role || password is not null)
                {
                    await refreshTokens.RevokeAllAsync(id, timeProvider.GetUtcNow(), token);
                }

                if (role != current.Role || updated.Value.Email != current.Email)
                {
                    audit.Write(IdentityAudit.OnUser(IdentityAudit.UserUpdated, id) with
                    {
                        OldValues = IdentityAudit.Values(current),
                        NewValues = IdentityAudit.Values(updated.Value),
                    });
                }

                return updated;
            },
            cancellationToken);
}
