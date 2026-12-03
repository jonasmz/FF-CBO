using System.Text.Json;
using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Api.Audit;

/// <summary>
/// Evento de auditoría. <c>userId</c> es nulo si el autor fue el sistema o el usuario ya no existe. <c>related</c>
/// lista las demás entidades que el evento refiere (la venta de un descuento, el empleado de una venta...).
/// </summary>
public sealed record AuditEventResponse(
    long Id,
    long? UserId,
    ActorType ActorType,
    string EventType,
    string EntityType,
    long? EntityId,
    Guid? OperationId,
    JsonElement? OldValues,
    JsonElement? NewValues,
    JsonElement Metadata,
    string? IpAddress,
    string? UserAgent,
    DateTimeOffset OccurredAt,
    IReadOnlyList<AuditReferenceResponse> Related)
{
    internal static AuditEventResponse From(AuditEventRecord audit) => new(
        audit.Id,
        audit.UserId?.Value,
        audit.ActorType,
        audit.EventType,
        audit.EntityType,
        audit.EntityId,
        audit.OperationId,
        audit.OldValues,
        audit.NewValues,
        audit.Metadata,
        audit.IpAddress,
        audit.UserAgent,
        audit.OccurredAt,
        [.. AuditReferences.Of(audit).Select(reference => new AuditReferenceResponse(reference.EntityType, reference.EntityId))]);
}

/// <summary>Entidad a la que el evento refiere; sus eventos se consultan con entityType y entityId.</summary>
public sealed record AuditReferenceResponse(string EntityType, long EntityId);
