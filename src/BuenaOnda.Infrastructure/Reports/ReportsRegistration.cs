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

        return services;
    }
}
