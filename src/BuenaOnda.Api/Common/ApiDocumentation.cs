using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace BuenaOnda.Api.Common;

/// <summary>
/// Documento OpenAPI y su interfaz interactiva en <c>/scalar</c>.
/// </summary>
internal static class ApiDocumentation
{
    private const string Title = "Buena Onda API";
    private const string BearerScheme = "Bearer";

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services) =>
        services.AddOpenApi(options => options
            .AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = Title;
                document.Info.Description = "API para la operación del restaurante.";

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Access token obtenido al iniciar sesión.",
                };
                return Task.CompletedTask;
            })
            .AddOperationTransformer((operation, context, _) =>
            {
                if (!context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
                {
                    operation.Security ??= [];
                    operation.Security.Add(new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = [],
                    });
                }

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

        app.MapOpenApi().AllowAnonymous();
        // Solo documentación local: sin telemetría, asistente ni barra de servicios externos de Scalar.
        app.MapScalarApiReference(options => options
                .WithTitle(Title)
                .AddPreferredSecuritySchemes(BearerScheme)
                .DisableTelemetry()
                .DisableAgent()
                .HideDeveloperTools())
            .AllowAnonymous();
    }
}
