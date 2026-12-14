using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Plantilla del correo con el enlace para definir una contraseña nueva.
/// </summary>
internal static class PasswordResetEmail
{
    public static EmailMessage Create(
        PasswordResetRequest request,
        PasswordResetSettings settings,
        string restaurantName) =>
        new(
            request.Email,
            $"{restaurantName}: definir una contraseña nueva",
            $"""
            Hola:

            Recibimos un pedido para definir una contraseña nueva en su cuenta de {restaurantName}.
            Abra este enlace para continuar:

            {settings.LinkFor(request)}

            El enlace vence en {PasswordResetSettings.TokenLifetime.TotalMinutes} minutos y sirve una sola vez.
            Si no hizo este pedido, ignore el correo: su contraseña no cambia.
            """,
            restaurantName);
}
