using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Domain.Sales;

/// <summary>Línea pedida en un reintegro.</summary>
public sealed record RefundLine(long SaleItemId, decimal Quantity, decimal UnitAmount, bool Restock);

/// <summary>Devolución pedida al confirmar un reintegro.</summary>
public sealed record RefundPaymentLine(PaymentMethod Method, decimal Amount, string? Reference);
