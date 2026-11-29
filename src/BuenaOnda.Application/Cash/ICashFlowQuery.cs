using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Application.Cash;

public interface ICashFlowQuery
{
    /// <summary>Totales de la sesión que alimentan el efectivo esperado.</summary>
    Task<CashFlow> GetAsync(long sessionId, CancellationToken cancellationToken = default);
}
