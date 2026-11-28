using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Identity;

/// <summary>
/// Cierra la sesión a la que pertenece un refresh token del usuario actual.
/// </summary>
public sealed class Logout(
    IRefreshTokenGenerator refreshTokenGenerator,
    IRefreshTokenRepository refreshTokens,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IUnitOfWork unitOfWork)
{
    /// <remarks>
    /// Un token inexistente o de otro usuario no produce cambios ni error: la respuesta no revela cuáles
    /// existen.
    /// </remarks>
    public Task<Result> ExecuteAsync(string refreshToken, CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync(
            async token =>
            {
                var current = await refreshTokens.FindForUpdateAsync(
                    refreshTokenGenerator.Hash(refreshToken), token);

                if (current is not null && current.UserId == currentUser.UserId)
                {
                    await refreshTokens.RevokeFamilyAsync(current.FamilyId, timeProvider.GetUtcNow(), token);
                }

                return Result.Success();
            },
            cancellationToken);
}
