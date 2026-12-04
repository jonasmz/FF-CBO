using System.Globalization;
using System.Threading.RateLimiting;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace BuenaOnda.Api.Identity;

internal static class SecurityRegistration
{
    /// <summary>Límite por IP de las lecturas públicas: 120 solicitudes por minuto.</summary>
    public const string PublicRateLimitPolicy = "public";

    /// <summary>
    /// Registra autenticación, autorización, usuario actual y limitación de solicitudes.
    /// </summary>
    public static IServiceCollection AddApiSecurity(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();

        services.AddJwtBearerAuthentication();

        // Todo endpoint exige autenticación salvo que se declare anónimo.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(AuthorizationPolicies.AdminOnly, policy => policy.RequireRole(Role.Admin.ToCode()));

        services.AddAuthRateLimiter();

        return services;
    }

    private static void AddJwtBearerAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // La configuración se lee al usarla, no al registrar los servicios.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                // Los datos del token conservan sus nombres (sub, role).
                bearer.MapInboundClaims = false;
                // La respuesta no explica por qué se rechazó el token.
                bearer.IncludeErrorDetails = false;

                var parameters = bearer.TokenValidationParameters;
                parameters.ValidIssuer = jwt.Value.Issuer;
                parameters.ValidAudience = jwt.Value.Audience;
                parameters.IssuerSigningKey = jwt.Value.CreateSecurityKey();
                parameters.ValidAlgorithms = [JwtOptions.Algorithm];
                parameters.ValidateIssuerSigningKey = true;
                parameters.ClockSkew = TimeSpan.Zero;
                parameters.NameClaimType = AccessTokenClaims.UserId;
                parameters.RoleClaimType = AccessTokenClaims.Role;
            });
    }

    private static void AddAuthRateLimiter(this IServiceCollection services)
    {
        services.AddOptions<AuthRateLimitOptions>()
            .BindConfiguration(AuthRateLimitOptions.SectionName)
            .Validate(
                options => options.PermitLimit > 0 && options.WindowSeconds > 0,
                "'Auth:RateLimit:PermitLimit' y 'Auth:RateLimit:WindowSeconds' deben ser mayores que cero.")
            .ValidateOnStart();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                return ValueTask.CompletedTask;
            };
            limiter.AddPolicy(PublicRateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
            limiter.AddPolicy(AuthRateLimitOptions.PolicyName, httpContext =>
            {
                var settings = httpContext.RequestServices
                    .GetRequiredService<IOptions<AuthRateLimitOptions>>().Value;

                return RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = settings.PermitLimit,
                        Window = TimeSpan.FromSeconds(settings.WindowSeconds),
                    });
            });
        });
    }
}
