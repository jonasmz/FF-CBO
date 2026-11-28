using BuenaOnda.Api.Common;
using BuenaOnda.Infrastructure;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BuenaOnda.Api.Health;

internal static class HealthEndpoints
{
    public static void MapHealthEndpoints(this IEndpointRouteBuilder routes)
    {
        var health = routes.MapGroup("/health")
            .WithTags("Salud")
            .AllowAnonymous();

        health.MapGet("/live", () => TypedResults.Ok(new HealthResponse(nameof(HealthStatus.Healthy))))
            .WithName("GetLiveness")
            .WithSummary("El proceso responde")
            .WithDescription("Acceso anónimo. No consulta ninguna dependencia.");

        health.MapGet("/ready", GetReadinessAsync)
            .WithName("GetReadiness")
            .WithSummary("La base está disponible")
            .WithDescription("Acceso anónimo. Responde 503 si no se puede consultar la base de datos.")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<Results<Ok<HealthResponse>, ProblemHttpResult>> GetReadinessAsync(
        HealthCheckService healthChecks,
        CancellationToken cancellationToken)
    {
        var report = await healthChecks.CheckHealthAsync(
            check => check.Tags.Contains(Infrastructure.DependencyInjection.ReadinessTag),
            cancellationToken);

        return report.Status == HealthStatus.Healthy
            ? TypedResults.Ok(new HealthResponse(nameof(HealthStatus.Healthy)))
            : TypedResults.Problem(ApiProblems.Create(
                StatusCodes.Status503ServiceUnavailable,
                "health.not_ready",
                "La base de datos no está disponible."));
    }
}

/// <summary>Estado informado por las comprobaciones de salud.</summary>
internal sealed record HealthResponse(string Status);
