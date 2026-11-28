using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

internal static class RefreshTokenRevocation
{
    public static async Task RevokeFamilyAsync(
        this IRefreshTokenRepository refreshTokens,
        Guid familyId,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        Revoke(await refreshTokens.ListUnrevokedByFamilyAsync(familyId, cancellationToken), now);

    /// <summary>Cierra todas las sesiones del usuario.</summary>
    /// <remarks>La transacción debe haber bloqueado antes al usuario.</remarks>
    public static async Task RevokeAllAsync(
        this IRefreshTokenRepository refreshTokens,
        UserId userId,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        Revoke(await refreshTokens.ListUnrevokedByUserAsync(userId, cancellationToken), now);

    private static void Revoke(IReadOnlyList<RefreshToken> tokens, DateTimeOffset now)
    {
        foreach (var token in tokens)
        {
            token.Revoke(now);
        }
    }
}
