using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Consulta de cuentas de usuario.
/// </summary>
public sealed class UserQueries(IUserAdministration users)
{
    public Task<Page<UserAccount>> ListAsync(PageRequest page, CancellationToken cancellationToken = default) =>
        users.ListAsync(page, cancellationToken);

    public async Task<Result<UserAccount>> GetAsync(UserId id, CancellationToken cancellationToken = default)
    {
        var user = await users.FindAsync(id, cancellationToken);

        if (user is null)
        {
            return IdentityErrors.UserNotFound;
        }

        return user;
    }
}
