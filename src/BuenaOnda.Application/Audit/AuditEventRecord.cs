using System.Text.Json;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Audit;

/// <summary>
/// Evento registrado, tal como se consulta.
/// </summary>
/// <param name="UserId">Usuario autor; <c>null</c> si fue el sistema o el usuario ya no existe.</param>
public sealed record AuditEventRecord(
    long Id,
    UserId? UserId,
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
    DateTimeOffset OccurredAt);
