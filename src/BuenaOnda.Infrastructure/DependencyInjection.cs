using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Infrastructure.Administration;
using BuenaOnda.Infrastructure.Audit;
using BuenaOnda.Infrastructure.Cash;
using BuenaOnda.Infrastructure.Catalog;
using BuenaOnda.Infrastructure.Email;
using BuenaOnda.Infrastructure.Identity;
using BuenaOnda.Infrastructure.Inventory;
using BuenaOnda.Infrastructure.Persistence;
using BuenaOnda.Infrastructure.Purchasing;
using BuenaOnda.Infrastructure.Reports;
using BuenaOnda.Infrastructure.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace BuenaOnda.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Etiqueta de las comprobaciones de salud que indican si se pueden atender solicitudes.
    /// </summary>
    public const string ReadinessTag = "ready";

    /// <summary>
    /// Registra los adaptadores de salida.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Se valida al arrancar el host y no al registrar: así la API no inicia sin cadena de conexión,
        // pero dotnet ef puede construir el modelo sin ella.
        services.AddOptions<DatabaseOptions>()
            .Configure(options => options.ConnectionString = configuration.GetConnectionString("Default"))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                "Falta la cadena de conexión 'ConnectionStrings:Default'.")
            .ValidateOnStart();

        // La cadena de conexión se lee al crear el contexto, no al registrar los servicios.
        services.AddDbContext<BuenaOndaDbContext>(options => options
            .UseNpgsql(
                configuration.GetConnectionString("Default"),
                npgsql => npgsql.SetPostgresVersion(17, 0))
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.TryAddSingleton(TimeProvider.System);
        // La auditoría toma la IP y el agente de usuario de la solicitud, si la hay.
        services.AddHttpContextAccessor();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<IAuditEventReader, AuditEventReader>();
        services.AddIdentityAdapters(configuration);
        services.AddEmailAdapters(configuration);
        services.AddAdministrationAdapters();
        services.AddCatalogAdapters();
        services.AddInventoryAdapters();
        services.AddPurchasingAdapters();
        services.AddCashAdapters();
        services.AddReportsAdapters();
        services.AddSalesAdapters();

        services.AddHealthChecks()
            .AddDbContextCheck<BuenaOndaDbContext>("database", tags: [ReadinessTag]);

        return services;
    }
}
