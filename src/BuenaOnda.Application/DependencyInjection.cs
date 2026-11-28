using BuenaOnda.Application.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registra los casos de uso. Cada módulo agrega aquí los suyos.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<Login>();
        services.AddScoped<RefreshSession>();
        services.AddScoped<Logout>();

        return services;
    }
}
