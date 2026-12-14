using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Plantilla del correo para quien recibe una cuenta nueva.
/// </summary>
internal static class InvitationEmail
{
    public static EmailMessage Create(
        PasswordResetRequest request,
        PasswordResetSettings settings,
        string restaurantName) =>
        new(
            request.Email,
            $"{restaurantName}: su cuenta nueva",
            $"""
            Hola:

            Se creó una cuenta de {restaurantName} con este correo. Abra este enlace para definir su contraseña:

            {settings.LinkFor(request)}

            El enlace vence en {PasswordResetSettings.TokenLifetime.TotalMinutes} minutos y sirve una sola vez.
            Si venció, pida otro con la opción para recuperar la contraseña.
            """,
            restaurantName);
}
