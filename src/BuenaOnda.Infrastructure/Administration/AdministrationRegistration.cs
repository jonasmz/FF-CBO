using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Common;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure.Administration;

internal static class AdministrationRegistration
{
    public static IServiceCollection AddAdministrationAdapters(this IServiceCollection services)
    {
        services.AddScoped<IRestaurantSettingsRepository, RestaurantSettingsRepository>();
        services.AddHostedService<RestaurantSettingsSeeder>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddOptions<RestaurantOptions>()
            .BindConfiguration(RestaurantOptions.SectionName)
            .Validate(
                options => options.HasValidTimeZone(),
                "'Restaurant:TimeZone' no es una zona horaria conocida.")
            .ValidateOnStart();
        services.AddSingleton<IRestaurantCalendar, RestaurantCalendar>();

        return services;
    }
}
