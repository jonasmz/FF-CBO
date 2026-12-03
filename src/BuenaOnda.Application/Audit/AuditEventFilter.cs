using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Audit;

/// <summary>
/// Condiciones de una consulta de eventos. Se cumplen todas las indicadas.
/// </summary>
public sealed record AuditEventFilter
{
    /// <summary>Usuario autor.</summary>
    public UserId? UserId { get; init; }

    public string? EntityType { get; init; }

    /// <summary>Requiere <see cref="EntityType"/>.</summary>
    public long? EntityId { get; init; }

    public string? EventType { get; init; }

    public Guid? OperationId { get; init; }

    /// <summary>Eventos que refieren a esta entidad desde sus valores o metadatos. Requiere <see cref="ReferencesId"/>.</summary>
    public string? ReferencesType { get; init; }

    public long? ReferencesId { get; init; }

    /// <summary>Ocurridos desde este instante, incluido.</summary>
    public DateTimeOffset? From { get; init; }

    /// <summary>Ocurridos antes de este instante.</summary>
    public DateTimeOffset? To { get; init; }
}
