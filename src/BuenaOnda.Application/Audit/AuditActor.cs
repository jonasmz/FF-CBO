using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Audit;

/// <summary>
/// Autor de un evento: un usuario identificado o el sistema.
/// </summary>
public sealed record AuditActor
{
    private AuditActor(ActorType type, UserId? userId)
    {
        Type = type;
        UserId = userId;
    }

    /// <summary>La aplicación, o una solicitud sin usuario identificado.</summary>
    public static AuditActor System { get; } = new(ActorType.System, null);

    public ActorType Type { get; }

    /// <summary>Identificador del usuario, o <c>null</c> si el autor es el sistema.</summary>
    public UserId? UserId { get; }

    public static AuditActor User(UserId userId) => new(ActorType.User, userId);
}
