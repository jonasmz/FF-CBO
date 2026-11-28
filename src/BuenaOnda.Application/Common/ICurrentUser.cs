using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Common;

/// <summary>
/// Usuario de la solicitud en curso.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Identificador del usuario, o <c>null</c> si no está autenticado.</summary>
    UserId? UserId { get; }

    /// <summary>Rol del usuario, o <c>null</c> si no está autenticado.</summary>
    Role? Role { get; }
}
