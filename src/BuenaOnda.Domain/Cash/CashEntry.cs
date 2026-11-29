using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Domain.Cash;

/// <summary>
/// Asiento del libro de caja. No se edita ni elimina: un error se compensa con el movimiento inverso
/// (RN-07-07). Un movimiento manual lo crea la sesión (<see cref="CashRegisterSession.RecordMovement"/>); los
/// de venta, anulación, cortesía y reintegro, la venta.
/// </summary>
public sealed class CashEntry : Entity<long>
{
    public const int DescriptionMaxLength = 500;

    // Para reconstruirlo desde la persistencia.
    private CashEntry()
    {
    }

    internal CashEntry(
        long cashRegisterSessionId,
        CashEntryType entryType,
        Money amount,
        string? description,
        UserId recordedByUserId,
        DateTimeOffset occurredAt)
    {
        CashRegisterSessionId = cashRegisterSessionId;
        EntryType = entryType;
        Amount = amount;
        Description = description;
        RecordedByUserId = recordedByUserId;
        OccurredAt = occurredAt;
    }

    public long CashRegisterSessionId { get; private set; }

    /// <summary>Venta que originó el asiento; solo la tiene uno de venta.</summary>
    public long? SaleId { get; private set; }

    /// <summary>Anulación o cortesía que originó el asiento, de su mismo tipo.</summary>
    public long? SaleAdjustmentId { get; private set; }

    /// <summary>Reintegro que originó el asiento; solo lo tiene uno de reintegro.</summary>
    public long? SaleRefundId { get; private set; }

    public CashEntryType EntryType { get; private set; }

    /// <summary>Importe con signo: positivo entra a la caja (RN-07-04).</summary>
    public Money Amount { get; private set; }

    /// <summary>Detalle del asiento; en un movimiento manual es su motivo.</summary>
    public string? Description { get; private set; }

    public UserId RecordedByUserId { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    // Ingreso por una venta completada, por su total.
    internal static CashEntry ForSale(
        long cashRegisterSessionId,
        long saleId,
        Money total,
        UserId recordedByUserId,
        DateTimeOffset now) =>
        new(cashRegisterSessionId, CashEntryType.Sale, total, description: null, recordedByUserId, now)
        {
            SaleId = saleId,
        };

    // Resta del resultado de ventas el importe de un ajuste confirmado. No mueve efectivo.
    internal static CashEntry ForAdjustment(
        long cashRegisterSessionId,
        SaleAdjustment adjustment,
        UserId recordedByUserId,
        DateTimeOffset now) =>
        new(
            cashRegisterSessionId,
            adjustment.AdjustmentType == AdjustmentType.ProductVoid
                ? CashEntryType.ProductVoid
                : CashEntryType.Courtesy,
            Money.From(-adjustment.Amount.Amount),
            description: null,
            recordedByUserId,
            now)
        {
            SaleAdjustmentId = adjustment.Id,
        };

    // Resta del resultado de ventas el total de un reintegro confirmado.
    internal static CashEntry ForRefund(
        long cashRegisterSessionId,
        Refund refund,
        UserId recordedByUserId,
        DateTimeOffset now) =>
        new(
            cashRegisterSessionId,
            CashEntryType.Refund,
            Money.From(-refund.TotalAmount.Amount),
            description: null,
            recordedByUserId,
            now)
        {
            SaleRefundId = refund.Id,
        };
}
