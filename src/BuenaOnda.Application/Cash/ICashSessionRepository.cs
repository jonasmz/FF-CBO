using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Application.Cash;

public interface ICashSessionRepository
{
    /// <summary>Sesiones, de la apertura más reciente a la más antigua.</summary>
    Task<Page<CashRegisterSession>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>La sesión abierta, o <c>null</c> si la caja está cerrada.</summary>
    Task<CashRegisterSession?> FindOpenAsync(CancellationToken cancellationToken = default);

    Task<CashRegisterSession?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sesión con sus datos vigentes; hasta que termine la transacción ninguna otra puede cambiarla ni
    /// escribir en ella. Toda escritura en una caja empieza aquí. Solo se llama dentro de una transacción.
    /// </summary>
    Task<CashRegisterSession?> LockAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda la sesión de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(CashRegisterSession session, CancellationToken cancellationToken = default);
}
