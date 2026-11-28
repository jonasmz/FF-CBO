using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Plantilla del correo con el enlace para definir una contraseña nueva.
/// </summary>
internal static class PasswordResetEmail
{
    public static EmailMessage Create(PasswordResetRequest request, PasswordResetSettings settings)
    {
        var url = settings.ClientUrl.AbsoluteUri;
        var separator = url.Contains('?') ? '&' : '?';
        var link = $"{url}{separator}email={Uri.EscapeDataString(request.Email)}"
            + $"&token={Uri.EscapeDataString(request.Token)}";

        return new EmailMessage(
            request.Email,
            "Buena Onda: definir una contraseña nueva",
            $"""
            Hola:

            Recibimos un pedido para definir una contraseña nueva en su cuenta de Buena Onda.
            Abra este enlace para continuar:

            {link}

            El enlace vence en {PasswordResetSettings.TokenLifetime.TotalMinutes} minutos y sirve una sola vez.
            Si no hizo este pedido, ignore el correo: su contraseña no cambia.
            """);
    }
}
