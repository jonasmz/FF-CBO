using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Identity;

public interface IRefreshTokenRepository
{
    /// <summary>
    /// Token con ese hash, o <c>null</c> si no existe.
    /// </summary>
    /// <remarks>
    /// Debe llamarse dentro de una transacción: hasta que termine, ninguna otra puede operar sobre las
    /// sesiones del mismo usuario.
    /// </remarks>
    Task<RefreshToken?> FindForUpdateAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RefreshToken>> ListUnrevokedByFamilyAsync(
        Guid familyId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RefreshToken>> ListUnrevokedByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    void Add(RefreshToken token);
}
