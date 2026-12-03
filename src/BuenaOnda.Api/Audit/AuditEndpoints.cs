using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Identity;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Audit;

internal static class AuditEndpoints
{
    public static void MapAuditEndpoints(this IEndpointRouteBuilder routes)
    {
        var events = routes.MapGroup("/audit-events")
            .WithTags("Auditoría")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        events.MapGet("/", ListAsync)
            .WithName("ListAuditEvents")
            .WithSummary("Consulta los eventos de auditoría")
            .WithDescription(
                "Solo ADMIN. Del más reciente al más antiguo. Filtros opcionales y combinables: userId "
                + "(autor), entityType y entityId (este requiere el primero), eventType, operationId, referencesType y referencesId (eventos que refieren a esa entidad, juntos), from "
                + "(incluido) y to (excluido), en ISO 8601; sin zona se toman como UTC. Paginado: page desde "
                + "1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        events.MapGet("/{id:long}", GetAsync)
            .WithName("GetAuditEvent")
            .WithSummary("Consulta un evento de auditoría")
            .WithDescription("Solo ADMIN.")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<Page<AuditEventResponse>>, ProblemHttpResult>> ListAsync(
        long? userId,
        string? entityType,
        long? entityId,
        string? eventType,
        Guid? operationId,
        string? referencesType,
        long? referencesId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int? page,
        int? pageSize,
        AuditQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var filter = new AuditEventFilter
        {
            UserId = userId is { } id ? new UserId(id) : null,
            // Un parámetro vacío no filtra.
            EntityType = string.IsNullOrWhiteSpace(entityType) ? null : entityType,
            EntityId = entityId,
            EventType = string.IsNullOrWhiteSpace(eventType) ? null : eventType,
            OperationId = operationId,
            ReferencesType = string.IsNullOrWhiteSpace(referencesType) ? null : referencesType,
            ReferencesId = referencesId,
            From = from,
            To = to,
        };
        var result = await queries.ListAsync(filter, request.Value, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        return TypedResults.Ok(new Page<AuditEventResponse>(
            [.. result.Value.Items.Select(AuditEventResponse.From)], result.Value.Total));
    }

    private static async Task<Results<Ok<AuditEventResponse>, ProblemHttpResult>> GetAsync(
        long id,
        AuditQueries queries,
        CancellationToken cancellationToken)
    {
        var result = await queries.GetAsync(id, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(AuditEventResponse.From(result.Value))
            : result.Error.ToProblem();
    }
}
