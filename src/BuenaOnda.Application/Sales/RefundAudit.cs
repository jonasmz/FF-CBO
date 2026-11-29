using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Eventos de auditoría de los reintegros.
/// </summary>
public static class RefundAudit
{
    public const string RefundEntity = "sale_refund";

    public const string Requested = "refunds.requested";
    public const string Confirmed = "refunds.confirmed";
    public const string Cancelled = "refunds.cancelled";

    /// <summary>Datos auditables de una solicitud.</summary>
    internal static Dictionary<string, object?> Values(Refund refund) => new()
    {
        ["saleId"] = refund.SaleId,
        ["totalAmount"] = refund.TotalAmount.Amount,
        ["reason"] = refund.Reason,
        ["status"] = refund.Status,
        ["items"] = refund.Items
            .Select(item => new Dictionary<string, object?>
            {
                ["refundItemId"] = item.Id,
                ["saleItemId"] = item.SaleItemId,
                ["quantity"] = item.Quantity,
                ["unitAmount"] = item.UnitAmount.Amount,
                ["amount"] = item.Amount.Amount,
                ["restock"] = item.Restock,
            })
            .ToList(),
    };

    /// <summary>Datos auditables de una confirmación, con sus devoluciones, su asiento y sus retornos.</summary>
    internal static Dictionary<string, object?> Confirmation(RefundConfirmation confirmation) =>
        new(Values(confirmation.Refund))
        {
            ["confirmedAt"] = confirmation.Refund.ConfirmedAt,
            ["payments"] = confirmation.Refund.Payments
                .Select(payment => new Dictionary<string, object?>
                {
                    ["refundPaymentId"] = payment.Id,
                    ["paymentMethodId"] = payment.PaymentMethodId,
                    ["amount"] = payment.Amount.Amount,
                    ["reference"] = payment.Reference,
                })
                .ToList(),
            ["cashEntryId"] = confirmation.CashEntry.Id,
            ["cashRegisterSessionId"] = confirmation.CashEntry.CashRegisterSessionId,
            ["stockMovements"] = SaleAudit.Movements(confirmation.StockMovements),
        };

    /// <summary>Estado de un reintegro.</summary>
    internal static Dictionary<string, object?> Status(RefundStatus status) => new()
    {
        ["status"] = status,
    };

    /// <summary>Evento sobre un reintegro.</summary>
    internal static AuditEntry On(string eventType, long refundId) => new(eventType, RefundEntity, refundId);
}
