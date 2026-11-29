using BuenaOnda.Application.Identity;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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
            .PersistKeysToDbContext<BuenaOndaDbContext>()
            .ProtectKeysWithConfiguredCertificate(configuration);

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

        services.Configure<DataProtectionTokenProviderOptions>(
            options => options.TokenLifespan = PasswordResetSettings.TokenLifetime);

        services.AddOptions<PasswordResetOptions>()
            .Bind(configuration.GetSection(PasswordResetOptions.SectionName))
            .Validate(
                options => options.HasValidUrl(),
                "'Auth:PasswordResetUrl' es obligatoria y debe ser una dirección http o https.")
            .ValidateOnStart();
        services.AddSingleton(provider => new PasswordResetSettings(
            new Uri(provider.GetRequiredService<IOptions<PasswordResetOptions>>().Value.PasswordResetUrl)));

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

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Issuer)
                    && !string.IsNullOrWhiteSpace(options.Audience)
                    && options.AccessTokenMinutes > 0
                    && options.RefreshTokenDays > 0,
                "Definir 'Jwt:Issuer' y 'Jwt:Audience'; 'Jwt:AccessTokenMinutes' y 'Jwt:RefreshTokenDays' "
                + "deben ser mayores que cero.")
            .Validate(
                options => options.HasStrongSigningKey(),
                $"'Jwt:SigningKey' es obligatoria y debe tener al menos {JwtOptions.MinSigningKeyBytes} bytes.")
            .ValidateOnStart();

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IUserAdministration, UserAdministrationService>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddSingleton<IRefreshTokenGenerator, RefreshTokenGenerator>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddSingleton(provider => new RefreshTokenPolicy(TimeSpan.FromDays(
            provider.GetRequiredService<IOptions<JwtOptions>>().Value.RefreshTokenDays)));
        services.AddHostedService<IdentitySeeder>();

        return services;
    }
}
