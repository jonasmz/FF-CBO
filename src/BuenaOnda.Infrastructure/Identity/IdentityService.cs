using System.Buffers.Text;
using System.Text;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Common;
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
    private const string UpdateAction = "actualizar el usuario";

    public async Task<AuthenticationAttempt> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await FindByEmailForUpdateAsync(email, cancellationToken);

        var attempted = user is null ? (UserId?)null : new UserId(user.Id);

        if (user?.PasswordHash is null || await userManager.IsLockedOutAsync(user))
        {
            // Mismo costo que una comprobación real, para que el tiempo de respuesta no delate la cuenta.
            userManager.PasswordHasher.HashPassword(new AppUser(), password);
            return new AuthenticationAttempt(null, AttemptedUserId: attempted);
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            return new AuthenticationAttempt(
                null,
                await RegisterFailedAttemptAsync(user) ? attempted : null,
                attempted);
        }

        if (!user.IsActive)
        {
            return new AuthenticationAttempt(null, AttemptedUserId: attempted);
        }

        user.AccessFailedCount = 0;
        user.LastLoginAt = timeProvider.GetUtcNow();
        (await userManager.UpdateAsync(user)).EnsureSucceeded(UpdateAction);

        return new AuthenticationAttempt(await ToAuthenticatedUserAsync(user));
    }

    public async Task<AuthenticatedUser?> FindActiveAsync(
        UserId id,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == id.Value, cancellationToken);

        return user is { IsActive: true } ? await ToAuthenticatedUserAsync(user) : null;
    }

    public async Task<PasswordResetRequest?> CreatePasswordResetAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = userManager.NormalizeEmail(email.Trim());
        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is not { IsActive: true })
        {
            return null;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);

        // Base64Url para que viaje en un enlace sin alterarse.
        return new PasswordResetRequest(user.Email!, Base64Url.EncodeToString(Encoding.UTF8.GetBytes(token)));
    }

    public async Task<Result<UserId>> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await FindByEmailForUpdateAsync(email, cancellationToken);

        if (user is not { IsActive: true } || !Base64Url.IsValid(token))
        {
            return IdentityErrors.InvalidResetToken;
        }

        // Cambiar la contraseña renueva el sello de seguridad, así que el token no vuelve a servir.
        var result = await userManager.ResetPasswordAsync(
            user, Encoding.UTF8.GetString(Base64Url.DecodeFromChars(token)), newPassword);

        if (!result.Succeeded)
        {
            return result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.InvalidToken))
                ? IdentityErrors.InvalidResetToken
                : PasswordRejection(result);
        }

        // Quien recibió el enlace puede volver a entrar aunque la cuenta estuviera bloqueada.
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        user.UpdatedAt = timeProvider.GetUtcNow();
        (await userManager.UpdateAsync(user)).EnsureSucceeded(UpdateAction);

        return new UserId(user.Id);
    }

    public async Task<PasswordChange> ChangePasswordAsync(
        UserId id,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var users = await dbContext.Users
            .FromSql($"SELECT * FROM users WHERE id = {id.Value} FOR UPDATE")
            .ToListAsync(cancellationToken);

        if (users is not [{ IsActive: true } user])
        {
            return new PasswordChange(IdentityErrors.AccountUnavailable);
        }

        // Bloqueada, no se comprueba nada: así no se puede seguir probando contraseñas.
        if (await userManager.IsLockedOutAsync(user))
        {
            return new PasswordChange(IdentityErrors.WrongCurrentPassword);
        }

        if (!await userManager.CheckPasswordAsync(user, currentPassword))
        {
            return new PasswordChange(
                IdentityErrors.WrongCurrentPassword,
                await RegisterFailedAttemptAsync(user));
        }

        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);

        if (!result.Succeeded)
        {
            return new PasswordChange(PasswordRejection(result));
        }

        user.AccessFailedCount = 0;
        user.UpdatedAt = timeProvider.GetUtcNow();
        (await userManager.UpdateAsync(user)).EnsureSucceeded(UpdateAction);

        return new PasswordChange(Result.Success());
    }

    // Cuenta un intento fallido de una cuenta sin bloqueo e indica si con él quedó bloqueada.
    private async Task<bool> RegisterFailedAttemptAsync(AppUser user)
    {
        (await userManager.AccessFailedAsync(user)).EnsureSucceeded(UpdateAction);
        return await userManager.IsLockedOutAsync(user);
    }

    // Solo se espera que falle la política de contraseñas; cualquier otro motivo es un error interno.
    private static DomainError PasswordRejection(IdentityResult result)
    {
        if (!result.Errors.All(error => error.Code.StartsWith("Password", StringComparison.Ordinal)))
        {
            result.EnsureSucceeded(UpdateAction);
        }

        return IdentityErrors.WeakPassword;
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
}
