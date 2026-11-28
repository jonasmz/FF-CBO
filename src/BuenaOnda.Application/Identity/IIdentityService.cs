using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Cuentas de usuario y sus credenciales.
/// </summary>
public interface IIdentityService
{
    /// <summary>
    /// Comprueba las credenciales. Devuelve <c>null</c> si no son válidas o la cuenta está inactiva o
    /// bloqueada.
    /// </summary>
    /// <remarks>
    /// Registra los intentos fallidos y el último acceso: debe llamarse dentro de una transacción, que
    /// se confirma también cuando devuelve <c>null</c>.
    /// </remarks>
    Task<AuthenticatedUser?> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    /// <summary>Usuario activo con ese identificador, o <c>null</c> si no existe o está inactivo.</summary>
    Task<AuthenticatedUser?> FindActiveAsync(UserId id, CancellationToken cancellationToken = default);
}
