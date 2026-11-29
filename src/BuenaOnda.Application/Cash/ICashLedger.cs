using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Libro de caja.
/// </summary>
public interface ICashLedger
{
    /// <summary>
    /// Guarda el asiento de inmediato, dentro de la transacción en curso, para asignarle el identificador. La
    /// sesión debe estar bloqueada con <see cref="ICashSessionRepository.LockAsync"/>.
    /// </summary>
    Task AddAsync(CashEntry entry, CancellationToken cancellationToken = default);

    /// <summary>Asientos de una sesión, del más reciente al más antiguo.</summary>
    Task<Page<CashEntry>> ListAsync(
        long sessionId,
        PageRequest page,
        CancellationToken cancellationToken = default);
}
