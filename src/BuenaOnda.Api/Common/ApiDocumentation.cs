using Scalar.AspNetCore;

namespace BuenaOnda.Api.Common;

/// <summary>
/// Documento OpenAPI y su interfaz interactiva en <c>/scalar</c>.
/// </summary>
internal static class ApiDocumentation
{
    private const string Title = "Buena Onda API";

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services) =>
        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = Title;
            document.Info.Description = "API para la operación del restaurante.";
            return Task.CompletedTask;
        }));

    /// <summary>
    /// Publica la documentación en desarrollo. En otros entornos requiere <c>OpenApi:Enabled=true</c>.
    /// </summary>
    public static void MapApiDocumentation(this WebApplication app)
    {
        var enabled = app.Configuration.GetValue<bool?>("OpenApi:Enabled") ?? app.Environment.IsDevelopment();

        if (!enabled)
        {
            return;
        }

        app.MapOpenApi();
        // Solo documentación local: sin telemetría, asistente ni barra de servicios externos de Scalar.
        app.MapScalarApiReference(options => options
            .WithTitle(Title)
            .DisableTelemetry()
            .DisableAgent()
            .HideDeveloperTools());
    }
}
