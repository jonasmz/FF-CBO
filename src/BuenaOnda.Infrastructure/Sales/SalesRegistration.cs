using BuenaOnda.Application.Sales;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure.Sales;

internal static class SalesRegistration
{
    public static IServiceCollection AddSalesAdapters(this IServiceCollection services)
    {
        services.AddScoped<ISaleRepository, SaleRepository>();
        services.AddScoped<IDiscountRepository, DiscountRepository>();
        services.AddScoped<IAdjustmentRepository, AdjustmentRepository>();

        return services;
    }
}
