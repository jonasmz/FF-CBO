namespace BuenaOnda.Application.Identity;

internal static class RefreshTokenRevocation
{
    public static async Task RevokeFamilyAsync(
        this IRefreshTokenRepository refreshTokens,
        Guid familyId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        foreach (var token in await refreshTokens.ListUnrevokedByFamilyAsync(familyId, cancellationToken))
        {
            token.Revoke(now);
        }
    }
}
