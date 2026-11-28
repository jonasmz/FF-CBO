namespace BuenaOnda.Application.Identity;

/// <summary>
/// Enlaces de recuperación de contraseña.
/// </summary>
/// <param name="ClientUrl">Dirección del cliente que recibe el correo y el token.</param>
public sealed record PasswordResetSettings(Uri ClientUrl)
{
    /// <summary>Validez de un enlace.</summary>
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);

    internal string LinkFor(PasswordResetRequest request)
    {
        var url = ClientUrl.AbsoluteUri;
        var separator = url.Contains('?') ? '&' : '?';

        return $"{url}{separator}email={Uri.EscapeDataString(request.Email)}"
            + $"&token={Uri.EscapeDataString(request.Token)}";
    }
}
