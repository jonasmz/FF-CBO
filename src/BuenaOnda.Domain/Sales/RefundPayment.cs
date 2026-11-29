using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Dinero devuelto por un medio de pago. Se registra al confirmar el reintegro y no se edita ni elimina.
/// </summary>
public sealed class RefundPayment : Entity<long>
{
    // Para reconstruirla desde la persistencia.
    private RefundPayment()
    {
    }

    internal RefundPayment(
        long paymentMethodId,
        long cashRegisterSessionId,
        Money amount,
        string? reference,
        UserId recordedByUserId,
        DateTimeOffset now)
    {
        PaymentMethodId = paymentMethodId;
        CashRegisterSessionId = cashRegisterSessionId;
        Amount = amount;
        Reference = reference;
        RecordedByUserId = recordedByUserId;
        RefundedAt = now;
    }

    public long RefundId { get; private set; }

    public long PaymentMethodId { get; private set; }

    /// <summary>Sesión de caja abierta desde la que se devolvió.</summary>
    public long CashRegisterSessionId { get; private set; }

    public Money Amount { get; private set; }

    /// <summary>Dato externo de la devolución, como el número de un comprobante.</summary>
    public string? Reference { get; private set; }

    public UserId RecordedByUserId { get; private set; }

    public DateTimeOffset RefundedAt { get; private set; }
}
