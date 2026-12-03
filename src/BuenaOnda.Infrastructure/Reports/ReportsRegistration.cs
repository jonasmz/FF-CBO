using BuenaOnda.Application.Reports;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure.Reports;

internal static class ReportsRegistration
{
    public static IServiceCollection AddReportsAdapters(this IServiceCollection services)
    {
        services.AddScoped<ISalesReportQuery, SalesReportQuery>();

        return services;
    }
}
