using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

internal static class RefreshTokenRevocation
{
    /// <returns>Cuántos tokens revocó.</returns>
    public static async Task<int> RevokeFamilyAsync(
        this IRefreshTokenRepository refreshTokens,
        Guid familyId,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        Revoke(await refreshTokens.ListUnrevokedByFamilyAsync(familyId, cancellationToken), now);

    /// <summary>Cierra todas las sesiones del usuario.</summary>
    /// <remarks>La transacción debe haber bloqueado antes al usuario.</remarks>
    public static async Task<int> RevokeAllAsync(
        this IRefreshTokenRepository refreshTokens,
        UserId userId,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        Revoke(await refreshTokens.ListUnrevokedByUserAsync(userId, cancellationToken), now);

    private static int Revoke(IReadOnlyList<RefreshToken> tokens, DateTimeOffset now)
    {
        foreach (var token in tokens)
        {
            token.Revoke(now);
        }

        return tokens.Count;
    }
}
