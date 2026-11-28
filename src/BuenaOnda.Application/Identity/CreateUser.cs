using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Da de alta un usuario y le envía el enlace para definir su contraseña.
/// </summary>
public sealed class CreateUser(
    IUserAdministration users,
    IIdentityService identity,
    IEmailSender emailSender,
    PasswordResetSettings settings,
    IUnitOfWork unitOfWork)
{
    public async Task<Result<UserAccount>> ExecuteAsync(
        string email,
        Role role,
        CancellationToken cancellationToken = default)
    {
        var result = await unitOfWork.ExecuteAsync(
            token => users.CreateAsync(email, role, token),
            cancellationToken);

        if (result.IsFailure)
        {
            return result;
        }

        // El correo sale solo cuando el alta ya quedó confirmada.
        var invitation = await identity.CreatePasswordResetAsync(result.Value.Email, cancellationToken);

        if (invitation is not null)
        {
            await emailSender.SendAsync(InvitationEmail.Create(invitation, settings), cancellationToken);
        }

        return result;
    }
}
