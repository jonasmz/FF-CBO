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
}
