using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Identity;

public static class IdentityErrors
{
    /// <summary>
    /// Único error del inicio de sesión: no distingue si el usuario existe, está inactivo o bloqueado.
    /// </summary>
    public static readonly DomainError InvalidCredentials = DomainError.Unauthenticated(
        "identity.invalid_credentials",
        "El correo o la contraseña no son válidos.");

    public static readonly DomainError InvalidRefreshToken = DomainError.Unauthenticated(
        "identity.invalid_refresh_token",
        "La sesión no es válida o venció. Inicie sesión nuevamente.");

    /// <summary>No distingue entre un token vencido, usado o ajeno y una cuenta inexistente o inactiva.</summary>
    public static readonly DomainError InvalidResetToken = DomainError.Validation(
        "identity.invalid_reset_token",
        "El enlace no es válido o venció. Pida uno nuevo.");

    public static readonly DomainError WeakPassword = DomainError.Validation(
        "identity.weak_password",
        "La contraseña debe tener al menos 10 caracteres, con mayúscula, minúscula y número.");

    public static readonly DomainError WrongCurrentPassword = DomainError.Validation(
        "identity.wrong_current_password",
        "La contraseña actual no es correcta.");

    public static readonly DomainError AccountUnavailable = DomainError.Unauthenticated(
        "identity.account_unavailable",
        "La cuenta no está disponible.");
}
