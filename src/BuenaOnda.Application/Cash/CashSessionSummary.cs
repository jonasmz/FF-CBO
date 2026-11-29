using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Arqueo completo de una sesión.
/// </summary>
/// <param name="Session">La sesión, con su cierre si lo tiene.</param>
/// <param name="PaymentMethods">Medios con cobros o devoluciones en la sesión, por nombre.</param>
/// <param name="CashFlow">Totales que determinan el efectivo esperado.</param>
/// <param name="ExpectedCashAmount">Efectivo que debería haber en la caja.</param>
/// <param name="EntryTotals">Movimientos manuales y resultado de ventas.</param>
public sealed record CashSessionSummary(
    CashSessionDetails Session,
    IReadOnlyList<PaymentMethodTotals> PaymentMethods,
    CashFlow CashFlow,
    decimal ExpectedCashAmount,
    CashEntryTotals EntryTotals);
