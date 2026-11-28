using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BuenaOnda.Infrastructure.Identity;

/// <summary>
/// Carga al arrancar los roles y el administrador inicial. Repetirlo no duplica datos.
/// </summary>
/// <remarks>
/// Requiere las migraciones aplicadas: si la base no está disponible o actualizada, la API no arranca.
/// </remarks>
internal sealed class IdentitySeeder(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<IdentitySeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BuenaOndaDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var audit = scope.ServiceProvider.GetRequiredService<IAuditWriter>();

        // Un usuario no puede quedar creado sin su rol.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await SeedRolesAsync(roleManager, audit);
        await SeedAdminAsync(userManager, audit);

        // Guarda los eventos de auditoría: Identity ya guardó lo demás.
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static async Task SeedRolesAsync(RoleManager<AppRole> roleManager, IAuditWriter audit)
    {
        foreach (var role in Enum.GetValues<Role>())
        {
            var name = role.ToCode();

            if (!await roleManager.RoleExistsAsync(name))
            {
                var created = new AppRole(name);
                (await roleManager.CreateAsync(created)).EnsureSucceeded($"crear el rol {name}");
                audit.Write(new AuditEntry(IdentityAudit.RoleCreated, IdentityAudit.RoleEntity, created.Id)
                {
                    NewValues = new Dictionary<string, object?> { ["name"] = name },
                });
            }
        }
    }

    // Solo actúa si no hay ningún administrador: cambiar la configuración no agrega ni modifica usuarios.
    private async Task SeedAdminAsync(UserManager<AppUser> userManager, IAuditWriter audit)
    {
        var adminRole = Role.Admin.ToCode();

        if ((await userManager.GetUsersInRoleAsync(adminRole)).Count > 0)
        {
            return;
        }

        var email = configuration["Seed:AdminEmail"]?.Trim();
        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            logger.LogWarning(
                "No hay ningún administrador. Definir 'Seed:AdminEmail' y 'Seed:AdminPassword' y reiniciar.");
            return;
        }

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            logger.LogWarning(
                "No se creó el administrador inicial: ya existe un usuario sin ese rol con 'Seed:AdminEmail'.");
            return;
        }

        var now = timeProvider.GetUtcNow();
        var admin = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            CreatedAt = now,
            UpdatedAt = now,
        };

        (await userManager.CreateAsync(admin, password)).EnsureSucceeded("crear el administrador inicial");
        (await userManager.AddToRoleAsync(admin, adminRole)).EnsureSucceeded("asignar el rol al administrador");
        audit.Write(new AuditEntry(IdentityAudit.UserCreated, IdentityAudit.UserEntity, admin.Id)
        {
            NewValues = new Dictionary<string, object?>
            {
                ["email"] = email,
                ["role"] = Role.Admin,
                ["isActive"] = admin.IsActive,
            },
        });

        logger.LogInformation("Administrador inicial creado con el identificador {UserId}", admin.Id);
    }
}
