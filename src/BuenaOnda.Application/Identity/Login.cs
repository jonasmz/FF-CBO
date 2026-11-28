using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Inicio de sesión con correo y contraseña.
/// </summary>
public sealed class Login(IIdentityService identity, IAccessTokenIssuer accessTokens, IUnitOfWork unitOfWork)
{
    public Task<Result<AccessToken>> ExecuteAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<AccessToken>(
            async token =>
            {
                var user = await identity.AuthenticateAsync(email, password, token);

                if (user is null)
                {
                    return IdentityErrors.InvalidCredentials;
                }

                return accessTokens.Issue(user);
            },
            // El intento fallido debe quedar registrado para el bloqueo de la cuenta.
            commitFailureWhen: error => error == IdentityErrors.InvalidCredentials,
            cancellationToken);
}
