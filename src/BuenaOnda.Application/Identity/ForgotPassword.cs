using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Envía el enlace de recuperación a un usuario activo.
/// </summary>
public sealed class ForgotPassword(
    IIdentityService identity,
    IEmailSender emailSender,
    PasswordResetSettings settings,
    IRestaurantSettingsRepository restaurant,
    PasswordResetThrottle throttle)
{
    /// <remarks>No informa si el correo corresponde a una cuenta ni si el envío se omitió por repetido.</remarks>
    public async Task ExecuteAsync(string email, CancellationToken cancellationToken = default)
    {
        var request = await identity.CreatePasswordResetAsync(email, cancellationToken);

        if (request is not null && throttle.TryAcquire(request.Email))
        {
            var name = (await restaurant.GetAsync(cancellationToken)).Name;
            await emailSender.SendAsync(PasswordResetEmail.Create(request, settings, name), cancellationToken);
        }
    }
}
