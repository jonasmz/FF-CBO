namespace BuenaOnda.Application.Identity;

/// <summary>
/// Enlaces de recuperación de contraseña.
/// </summary>
/// <param name="ClientUrl">Dirección del cliente que recibe el correo y el token.</param>
public sealed record PasswordResetSettings(Uri ClientUrl)
{
    /// <summary>Validez de un enlace.</summary>
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);
}
