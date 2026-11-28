using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Cambia el correo o el rol de un usuario. Un cambio de rol cierra sus sesiones.
/// </summary>
public sealed class UpdateUser(
    IUserAdministration users,
    IRefreshTokenRepository refreshTokens,
    TimeProvider timeProvider,
    IUnitOfWork unitOfWork)
{
    public Task<Result<UserAccount>> ExecuteAsync(
        UserId id,
        string email,
        Role role,
        string version,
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

                if (updated.IsSuccess && role != current.Role)
                {
                    await refreshTokens.RevokeAllAsync(id, timeProvider.GetUtcNow(), token);
                }

                return updated;
            },
            cancellationToken);
}
