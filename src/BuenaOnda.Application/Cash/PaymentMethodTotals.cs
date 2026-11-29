namespace BuenaOnda.Application.Cash;

/// <summary>
/// Cobros y devoluciones de una sesión por un medio de pago; ambos importes son positivos o cero.
/// </summary>
public sealed record PaymentMethodTotals(
    long PaymentMethodId,
    string Code,
    string Name,
    bool AffectsCashBalance,
    decimal PaymentsAmount,
    decimal RefundsAmount);
