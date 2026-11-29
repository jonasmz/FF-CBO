using BuenaOnda.Application.Purchasing;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure.Purchasing;

internal static class PurchasingRegistration
{
    public static IServiceCollection AddPurchasingAdapters(this IServiceCollection services)
    {
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();

        return services;
    }
}
