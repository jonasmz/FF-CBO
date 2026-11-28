using System.Net;
using BuenaOnda.Application.Audit;

namespace BuenaOnda.Infrastructure.Audit;

/// <summary>
/// Fila de <c>audit_events</c>. Solo se inserta: no se modifica ni se elimina (RN-02-02).
/// </summary>
internal sealed class AuditEvent
{
    public long Id { get; private set; }

    public long? UserId { get; init; }

    public ActorType ActorType { get; init; }

    public required string EventType { get; init; }

    public required string EntityType { get; init; }

    public long? EntityId { get; init; }

    public Guid? OperationId { get; init; }

    /// <summary>Documento JSON.</summary>
    public string? OldValues { get; init; }

    /// <summary>Documento JSON.</summary>
    public string? NewValues { get; init; }

    /// <summary>Documento JSON.</summary>
    public required string Metadata { get; init; }

    public IPAddress? IpAddress { get; init; }

    public string? UserAgent { get; init; }

    public DateTimeOffset OccurredAt { get; init; }
}
