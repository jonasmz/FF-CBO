using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Reintegro de una venta, con sus líneas y devoluciones.
/// </summary>
public sealed record RefundDetails(
    long Id,
    long SaleId,
    decimal TotalAmount,
    string Reason,
    RefundStatus Status,
    long CreatedByUserId,
    long? ConfirmedByUserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? CancelledAt,
    IReadOnlyList<RefundItemDetails> Items,
    IReadOnlyList<RefundPaymentDetails> Payments)
{
    /// <param name="refund">Reintegro ya guardado.</param>
    public static RefundDetails From(Refund refund) => new(
        refund.Id,
        refund.SaleId,
        refund.TotalAmount.Amount,
        refund.Reason,
        refund.Status,
        refund.CreatedByUserId.Value,
        refund.ConfirmedByUserId?.Value,
        refund.CreatedAt,
        refund.ConfirmedAt,
        refund.CancelledAt,
        [
            .. refund.Items.Select(item => new RefundItemDetails(
                item.Id,
                item.SaleItemId,
                item.Quantity,
                item.UnitAmount.Amount,
                item.Amount.Amount,
                item.Restock)),
        ],
        [
            .. refund.Payments.Select(payment => new RefundPaymentDetails(
                payment.Id,
                payment.PaymentMethodId,
                payment.CashRegisterSessionId,
                payment.Amount.Amount,
                payment.Reference,
                payment.RecordedByUserId.Value,
                payment.RefundedAt)),
        ]);
}

public sealed record RefundItemDetails(
    long Id,
    long SaleItemId,
    decimal Quantity,
    decimal UnitAmount,
    decimal Amount,
    bool Restock);

public sealed record RefundPaymentDetails(
    long Id,
    long PaymentMethodId,
    long CashRegisterSessionId,
    decimal Amount,
    string? Reference,
    long RecordedByUserId,
    DateTimeOffset RefundedAt);
