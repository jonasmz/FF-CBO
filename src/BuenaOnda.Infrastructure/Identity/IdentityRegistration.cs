using BuenaOnda.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure.Identity;

internal static class IdentityRegistration
{
    private const int DefaultMaxFailedAttempts = 5;
    private const int DefaultLockoutMinutes = 15;

    public static IServiceCollection AddIdentityAdapters(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Las claves viven en la base para que los tokens sobrevivan reinicios.
        services.AddDataProtection()
            .SetApplicationName("BuenaOnda")
            .PersistKeysToDbContext<BuenaOndaDbContext>();

        services.AddIdentityCore<AppUser>(options =>
            {
                // Sin passkeys.
                options.Stores.SchemaVersion = IdentitySchemaVersions.Version2;

                options.User.RequireUniqueEmail = true;
                // El nombre de usuario es el email, ya validado como tal: no se restringen sus caracteres.
                options.User.AllowedUserNameCharacters = string.Empty;

                options.Password.RequiredLength = 10;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<AppRole>()
            .AddEntityFrameworkStores<BuenaOndaDbContext>()
            .AddDefaultTokenProviders();

        services.AddOptions<IdentityOptions>()
            .Configure(options =>
            {
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts =
                    configuration.GetValue("Auth:Lockout:MaxFailedAttempts", DefaultMaxFailedAttempts);
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(
                    configuration.GetValue("Auth:Lockout:Minutes", DefaultLockoutMinutes));
            })
            .Validate(
                options => options.Lockout.MaxFailedAccessAttempts > 0
                    && options.Lockout.DefaultLockoutTimeSpan > TimeSpan.Zero,
                "'Auth:Lockout:MaxFailedAttempts' y 'Auth:Lockout:Minutes' deben ser mayores que cero.")
            .ValidateOnStart();

        services.AddHostedService<IdentitySeeder>();

        return services;
    }
}
