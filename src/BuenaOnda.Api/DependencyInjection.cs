using System.Text.Json;
using System.Text.Json.Serialization;
using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Api.PrintAgent;
using BuenaOnda.Application.Common;

namespace BuenaOnda.Api;

internal static class DependencyInjection
{
    /// <summary>
    /// Registra el adaptador HTTP: JSON, validación, errores, documentación y seguridad.
    /// </summary>
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        // Los nombres en camelCase son el valor por defecto; los enumerados viajan como texto
        // en UPPER_SNAKE_CASE (CashIn -> CASH_IN), también en el documento OpenAPI.
        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(
            new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper, allowIntegerValues: false)));

        // Valida con DataAnnotations los parámetros y cuerpos de los endpoints.
        // Los tipos de solicitud deben ser públicos: el generador ignora los demás sin avisar.
        services.AddValidation();

        // En todos los entornos, las solicitudes mal formadas pasan por el manejador de excepciones.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

        services.AddProblemDetails(options => options.CustomizeProblemDetails = ApiProblems.Customize);
        services.AddSingleton<IProblemDetailsWriter, FallbackProblemDetailsWriter>();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddApiDocumentation();
        services.AddApiSecurity();
        services.AddApiNetworking();
        services.AddScoped<IOperationContext, OperationContext>();
        services.AddSingleton<PrintAgentPackages>();

        return services;
    }
}
