using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Cash;

/// <summary>
/// Totales de una sesión que, junto con la apertura, determinan el efectivo esperado.
/// </summary>
/// <param name="ManualNet">Suma con signo de los ingresos y egresos manuales.</param>
public sealed record CashFlow(Money ManualNet);
