using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Identity;

internal sealed class IdentityService(
    BuenaOndaDbContext dbContext,
    UserManager<AppUser> userManager,
    TimeProvider timeProvider) : IIdentityService
{
    public async Task<AuthenticatedUser?> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await FindByEmailForUpdateAsync(email, cancellationToken);

        if (user?.PasswordHash is null || await userManager.IsLockedOutAsync(user))
        {
            // Mismo costo que una comprobación real, para que el tiempo de respuesta no delate la cuenta.
            userManager.PasswordHasher.HashPassword(new AppUser(), password);
            return null;
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            EnsureSucceeded(await userManager.AccessFailedAsync(user));
            return null;
        }

        if (!user.IsActive)
        {
            return null;
        }

        user.AccessFailedCount = 0;
        user.LastLoginAt = timeProvider.GetUtcNow();
        EnsureSucceeded(await userManager.UpdateAsync(user));

        return await ToAuthenticatedUserAsync(user);
    }

    public async Task<AuthenticatedUser?> FindActiveAsync(
        UserId id,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == id.Value, cancellationToken);

        return user is { IsActive: true } ? await ToAuthenticatedUserAsync(user) : null;
    }

    private async Task<AuthenticatedUser> ToAuthenticatedUserAsync(AppUser user)
    {
        var roleName = (await userManager.GetRolesAsync(user)).Single();
        var role = RoleCodes.FromCode(roleName)
            ?? throw new InvalidOperationException($"El usuario {user.Id} tiene un rol desconocido.");

        return new AuthenticatedUser(new UserId(user.Id), user.Email!, role);
    }

    // Bloquear la fila serializa los intentos simultáneos: todos cuentan para el bloqueo de la cuenta.
    private async Task<AppUser?> FindByEmailForUpdateAsync(string email, CancellationToken cancellationToken)
    {
        var normalizedEmail = userManager.NormalizeEmail(email.Trim());
        var users = await dbContext.Users
            .FromSql($"SELECT * FROM users WHERE normalized_email = {normalizedEmail} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return users.SingleOrDefault();
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var codes = string.Join(", ", result.Errors.Select(error => error.Code));
            throw new InvalidOperationException($"No se pudo actualizar el usuario: {codes}.");
        }
    }
}
