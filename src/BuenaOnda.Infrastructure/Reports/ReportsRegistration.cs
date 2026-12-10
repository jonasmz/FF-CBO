using BuenaOnda.Application.Reports;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure.Reports;

internal static class ReportsRegistration
{
    public static IServiceCollection AddReportsAdapters(this IServiceCollection services)
    {
        services.AddScoped<ISalesReportQuery, SalesReportQuery>();
        services.AddScoped<ICollectionsQuery, CollectionsQuery>();
        services.AddScoped<ISalesPaymentsQuery, SalesPaymentsQuery>();
        services.AddScoped<ICashReportQuery, CashReportQuery>();
        services.AddScoped<IPurchasesReportQuery, PurchasesReportQuery>();

        return services;
    }
}
