using BuenaOnda.Application.Cash;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure.Cash;

internal static class CashRegistration
{
    public static IServiceCollection AddCashAdapters(this IServiceCollection services)
    {
        services.AddScoped<IPaymentMethodRepository, PaymentMethodRepository>();
        services.AddHostedService<PaymentMethodSeeder>();

        return services;
    }
}
