using System.Net;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;

namespace BuenaOnda.Api.Common;

/// <summary>
/// Proxy inverso (sección <c>ReverseProxy</c>) y orígenes web admitidos (sección <c>Cors</c>).
/// </summary>
internal static class NetworkRegistration
{
    private const string KnownProxiesKey = "ReverseProxy:KnownProxies";
    private const string AllowedOriginsKey = "Cors:AllowedOrigins";

    public static IServiceCollection AddApiNetworking(this IServiceCollection services)
    {
        // Sin proxies declarados no se lee ninguna cabecera reenviada: cualquier cliente podría falsear
        // su IP, que es la que usan el límite de solicitudes y la auditoría.
        services.AddOptions<ForwardedHeadersOptions>()
            .Configure<IConfiguration>((options, configuration) =>
            {
                var proxies = ReadList(configuration, KnownProxiesKey);

                if (proxies.Length == 0)
                {
                    return;
                }

                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                // Por defecto se confía en la propia máquina: solo valen los declarados.
                options.KnownProxies.Clear();
                options.KnownIPNetworks.Clear();

                foreach (var proxy in proxies)
                {
                    options.KnownProxies.Add(IPAddress.TryParse(proxy, out var address)
                        ? address
                        : throw new InvalidOperationException(
                            $"'{KnownProxiesKey}' solo admite direcciones IP separadas por comas."));
                }
            })
            .ValidateOnStart();

        // Sin orígenes declarados, un navegador no puede llamar a la API desde otro sitio.
        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IConfiguration>((options, configuration) =>
            {
                var origins = ReadList(configuration, AllowedOriginsKey);

                if (!origins.All(IsOrigin))
                {
                    throw new InvalidOperationException(
                        $"'{AllowedOriginsKey}' solo admite orígenes como https://app.example.com, sin ruta "
                        + "ni barra final, separados por comas.");
                }

                // Sin credenciales del navegador: el token viaja en la cabecera Authorization.
                options.AddDefaultPolicy(policy => policy
                    .WithOrigins(origins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .WithExposedHeaders(CorrelationIdMiddleware.HeaderName, "Retry-After", "Location"));
            })
            .ValidateOnStart();

        return services;
    }

    private static string[] ReadList(IConfiguration configuration, string key) =>
        configuration[key]?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        ?? [];

    private static bool IsOrigin(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && string.Equals(uri.GetLeftPart(UriPartial.Authority), value, StringComparison.OrdinalIgnoreCase);
}
