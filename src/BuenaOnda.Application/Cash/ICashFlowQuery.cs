using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Application.Cash;

public interface ICashFlowQuery
{
    /// <summary>Totales de la sesión que alimentan el efectivo esperado.</summary>
    Task<CashFlow> GetAsync(long sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cobros y devoluciones de la sesión de cada medio de pago que los tenga, por nombre.
    /// </summary>
    Task<IReadOnlyList<PaymentMethodTotals>> GetTotalsByPaymentMethodAsync(
        long sessionId,
        CancellationToken cancellationToken = default);

    /// <summary>Suma de los asientos de la sesión por tipo.</summary>
    Task<CashEntryTotals> GetEntryTotalsAsync(long sessionId, CancellationToken cancellationToken = default);
}
