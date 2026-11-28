using BuenaOnda.Application.Common;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registra los adaptadores de salida.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // La cadena de conexión se lee al crear el contexto, no al registrar los servicios.
        services.AddDbContext<BuenaOndaDbContext>(options => options
            .UseNpgsql(
                configuration.GetConnectionString("Default"),
                npgsql => npgsql.SetPostgresVersion(17, 0))
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
