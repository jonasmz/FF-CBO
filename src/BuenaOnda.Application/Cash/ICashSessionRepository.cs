using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Application.Cash;

public interface ICashSessionRepository
{
    /// <summary>La sesión abierta, o <c>null</c> si la caja está cerrada.</summary>
    Task<CashRegisterSession?> FindOpenAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda la sesión de inmediato, dentro de la transacción en curso, para asignarle el identificador.
    /// </summary>
    Task AddAsync(CashRegisterSession session, CancellationToken cancellationToken = default);
}
