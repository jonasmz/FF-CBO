using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Identity;

internal sealed class UserAdministrationService(
    BuenaOndaDbContext dbContext,
    UserManager<AppUser> userManager,
    TimeProvider timeProvider) : IUserAdministration
{
    public async Task<Page<UserAccount>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var total = await dbContext.Users.CountAsync(cancellationToken);
        var users = await dbContext.Users.AsNoTracking()
            .OrderBy(user => user.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        var ids = users.Select(user => user.Id).ToList();
        var roles = await (
                from userRole in dbContext.UserRoles
                join role in dbContext.Roles on userRole.RoleId equals role.Id
                where ids.Contains(userRole.UserId)
                select new { userRole.UserId, role.Name })
            .ToDictionaryAsync(row => row.UserId, row => row.Name!, cancellationToken);

        return new Page<UserAccount>([.. users.Select(user => ToAccount(user, roles[user.Id]))], total);
    }

    public async Task<UserAccount?> FindAsync(UserId id, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == id.Value, cancellationToken);

        return user is null ? null : await ToAccountAsync(user);
    }

    // La fila del rol ADMIN hace de cerrojo. NO KEY UPDATE no frena las asignaciones de rol.
    public async Task LockAdministratorsAsync(CancellationToken cancellationToken = default)
    {
        var adminRole = Role.Admin.ToCode();
        await dbContext.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM roles WHERE name = {adminRole} FOR NO KEY UPDATE",
            cancellationToken);
    }

    public async Task<UserAccount?> FindForUpdateAsync(UserId id, CancellationToken cancellationToken = default)
    {
        var users = await dbContext.Users
            .FromSql($"SELECT * FROM users WHERE id = {id.Value} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return users is [var user] ? await ToAccountAsync(user) : null;
    }

    public Task<bool> HasOtherActiveAdminAsync(UserId id, CancellationToken cancellationToken = default)
    {
        var adminRole = Role.Admin.ToCode();

        // Sin contraseña todavía no puede iniciar sesión, así que no cuenta.
        return (
                from user in dbContext.Users
                join userRole in dbContext.UserRoles on user.Id equals userRole.UserId
                join role in dbContext.Roles on userRole.RoleId equals role.Id
                where role.Name == adminRole && user.Id != id.Value && user.IsActive && user.PasswordHash != null
                select user)
            .AnyAsync(cancellationToken);
    }

    public Task<bool> IsEmployeeLinkedAsync(long employeeId, CancellationToken cancellationToken = default) =>
        dbContext.Users.AnyAsync(user => user.EmployeeId == employeeId, cancellationToken);

    public async Task<UserAccount> SetEmployeeAsync(
        UserId id,
        long? employeeId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAsync(id);
        user.EmployeeId = employeeId;
        user.UpdatedAt = timeProvider.GetUtcNow();
        (await userManager.UpdateAsync(user)).EnsureSucceeded("vincular el empleado");

        return await ToAccountAsync(user);
    }

    public async Task<Result<UserAccount>> CreateAsync(
        string email,
        Role role,
        string? password = null,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var user = new AppUser
        {
            UserName = email.Trim(),
            Email = email.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
        };

        var created = password is null
            ? await userManager.CreateAsync(user)
            : await userManager.CreateAsync(user, password);

        if (!created.Succeeded)
        {
            return created.Errors.Any(error => error.Code.StartsWith("Password", StringComparison.Ordinal))
                ? IdentityErrors.WeakPassword
                : EmailRejection(created, "crear el usuario");
        }

        (await userManager.AddToRoleAsync(user, role.ToCode())).EnsureSucceeded("asignar el rol");

        return ToAccount(user, role.ToCode());
    }

    public async Task<Result> SetPasswordAsync(
        UserId id,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAsync(id);
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, password);

        if (!result.Succeeded)
        {
            if (result.Errors.All(error => error.Code.StartsWith("Password", StringComparison.Ordinal)))
            {
                return IdentityErrors.WeakPassword;
            }

            result.EnsureSucceeded("definir la contraseña");
        }

        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        user.UpdatedAt = timeProvider.GetUtcNow();
        (await userManager.UpdateAsync(user)).EnsureSucceeded("definir la contraseña");

        return Result.Success();
    }

    public async Task<Result<UserAccount>> UpdateAsync(
        UserId id,
        string email,
        Role role,
        CancellationToken cancellationToken = default)
    {
        var user = await GetAsync(id);
        var newEmail = email.Trim();
        var currentRole = (await userManager.GetRolesAsync(user)).Single();
        var emailChanged = user.Email != newEmail;

        if (!emailChanged && currentRole == role.ToCode())
        {
            return ToAccount(user, currentRole);
        }

        user.UpdatedAt = timeProvider.GetUtcNow();

        if (emailChanged)
        {
            user.Email = newEmail;
            user.UserName = newEmail;
            // El sello nuevo invalida los enlaces enviados al correo anterior.
            var updated = await userManager.UpdateSecurityStampAsync(user);

            if (!updated.Succeeded)
            {
                return EmailRejection(updated, "actualizar el usuario");
            }
        }

        if (currentRole != role.ToCode())
        {
            // Primero se quita: solo se admite un rol por usuario.
            (await userManager.RemoveFromRoleAsync(user, currentRole)).EnsureSucceeded("quitar el rol");
            (await userManager.AddToRoleAsync(user, role.ToCode())).EnsureSucceeded("asignar el rol");
        }

        return ToAccount(user, role.ToCode());
    }

    public async Task SetActiveAsync(UserId id, bool isActive, CancellationToken cancellationToken = default)
    {
        var user = await GetAsync(id);
        user.IsActive = isActive;
        user.UpdatedAt = timeProvider.GetUtcNow();

        var result = isActive
            ? await userManager.UpdateAsync(user)
            : await userManager.UpdateSecurityStampAsync(user);

        result.EnsureSucceeded("cambiar el estado del usuario");
    }

    private async Task<AppUser> GetAsync(UserId id) =>
        await dbContext.Users.FindAsync(id.Value)
        ?? throw new InvalidOperationException($"No existe el usuario {id.Value}.");

    // Solo se espera que Identity rechace el correo; cualquier otro motivo es un error interno.
    private static DomainError EmailRejection(IdentityResult result, string action)
    {
        var codes = result.Errors.Select(error => error.Code).ToList();

        if (codes.Contains(nameof(IdentityErrorDescriber.DuplicateEmail))
            || codes.Contains(nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return IdentityErrors.EmailInUse;
        }

        if (codes.Contains(nameof(IdentityErrorDescriber.InvalidEmail)))
        {
            return IdentityErrors.InvalidEmail;
        }

        result.EnsureSucceeded(action);
        throw new InvalidOperationException($"Identity rechazó {action} sin indicar el motivo.");
    }

    private async Task<UserAccount> ToAccountAsync(AppUser user) =>
        ToAccount(user, (await userManager.GetRolesAsync(user)).Single());

    private static UserAccount ToAccount(AppUser user, string roleName) => new(
        new UserId(user.Id),
        user.Email!,
        RoleCodes.FromCode(roleName)
            ?? throw new InvalidOperationException($"El usuario {user.Id} tiene un rol desconocido."),
        user.IsActive,
        user.PasswordHash is not null,
        user.EmployeeId,
        user.LastLoginAt,
        user.CreatedAt,
        user.UpdatedAt,
        user.ConcurrencyStamp!);
}
