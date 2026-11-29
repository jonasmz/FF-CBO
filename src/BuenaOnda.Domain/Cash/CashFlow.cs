using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Cash;

/// <summary>
/// Totales de una sesión que, junto con la apertura, determinan el efectivo esperado.
/// </summary>
/// <param name="CashPayments">Suma de los cobros con medios que afectan el efectivo.</param>
/// <param name="CashRefunds">Suma de las devoluciones con medios que afectan el efectivo.</param>
/// <param name="ManualNet">Suma con signo de los ingresos y egresos manuales.</param>
public sealed record CashFlow(Money CashPayments, Money CashRefunds, Money ManualNet);
