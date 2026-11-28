using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Identity;

internal sealed class RefreshTokenRepository(BuenaOndaDbContext dbContext) : IRefreshTokenRepository
{
    public async Task<RefreshToken?> FindForUpdateAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        // Se bloquea al usuario y no solo el token: así una revocación de la familia no puede cruzarse
        // con una rotación que esté agregando un token nuevo.
        await dbContext.Database.ExecuteSqlAsync(
            $"""
            SELECT 1 FROM users
            WHERE id = (SELECT user_id FROM refresh_tokens WHERE token_hash = {tokenHash})
            FOR UPDATE
            """,
            cancellationToken);

        // Consulta posterior al bloqueo: ve lo que confirmaron las transacciones anteriores.
        return await dbContext.Set<RefreshToken>()
            .Include(token => token.ReplacedBy)
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
    }

    public async Task<IReadOnlyList<RefreshToken>> ListUnrevokedByFamilyAsync(
        Guid familyId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Set<RefreshToken>()
            .Where(token => token.FamilyId == familyId && token.RevokedAt == null)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RefreshToken>> ListUnrevokedByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Set<RefreshToken>()
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ToListAsync(cancellationToken);

    public void Add(RefreshToken token) => dbContext.Add(token);
}
