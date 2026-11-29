using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Cobro de una venta. Solo se crea como parte de una <see cref="Sale"/> y no se edita ni elimina
/// (RN-08-19).
/// </summary>
public sealed class Payment : Entity<long>
{
    public const int ReferenceMaxLength = 255;

    // Para reconstruirlo desde la persistencia.
    private Payment()
    {
    }

    internal Payment(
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
        PaidAt = now;
    }

    public long SaleId { get; private set; }

    public long PaymentMethodId { get; private set; }

    /// <summary>Sesión de caja abierta en la que se cobró.</summary>
    public long CashRegisterSessionId { get; private set; }

    /// <summary>Importe aplicado a la venta; el vuelto no se guarda (RN-08-18).</summary>
    public Money Amount { get; private set; }

    /// <summary>Dato externo del cobro, como el número de un comprobante.</summary>
    public string? Reference { get; private set; }

    public UserId RecordedByUserId { get; private set; }

    public DateTimeOffset PaidAt { get; private set; }
}
