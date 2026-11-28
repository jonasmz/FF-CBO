using BuenaOnda.Application.Administration;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure.Administration;

internal static class AdministrationRegistration
{
    public static IServiceCollection AddAdministrationAdapters(this IServiceCollection services)
    {
        services.AddScoped<IRestaurantSettingsRepository, RestaurantSettingsRepository>();
        services.AddHostedService<RestaurantSettingsSeeder>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();

        return services;
    }
}
