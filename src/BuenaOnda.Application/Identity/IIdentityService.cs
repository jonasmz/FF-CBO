using BuenaOnda.Domain.Common;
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

    /// <summary>
    /// Token para definir una contraseña nueva, o <c>null</c> si no hay un usuario activo con ese correo.
    /// </summary>
    Task<PasswordResetRequest?> CreatePasswordResetAsync(
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Define la contraseña con un token de recuperación, quita el bloqueo de la cuenta y devuelve el
    /// usuario.
    /// </summary>
    /// <remarks>
    /// Debe llamarse dentro de una transacción: hasta que termine, ninguna otra puede operar sobre las
    /// sesiones del usuario.
    /// </remarks>
    Task<Result<UserId>> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cambia la contraseña comprobando la actual.
    /// </summary>
    /// <remarks>
    /// Debe llamarse dentro de una transacción: hasta que termine, ninguna otra puede operar sobre las
    /// sesiones del usuario. Ante <see cref="IdentityErrors.WrongCurrentPassword"/> registra el intento,
    /// por lo que la transacción debe confirmarse.
    /// </remarks>
    Task<Result> ChangePasswordAsync(
        UserId id,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);
}

/// <summary>Datos de un enlace de recuperación. El token es opaco.</summary>
public sealed record PasswordResetRequest(string Email, string Token);
