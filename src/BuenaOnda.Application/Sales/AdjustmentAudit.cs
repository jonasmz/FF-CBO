using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Eventos de auditoría de las anulaciones y cortesías.
/// </summary>
public static class AdjustmentAudit
{
    public const string AdjustmentEntity = "sale_adjustment";

    public const string Requested = "adjustments.requested";
    public const string Confirmed = "adjustments.confirmed";
    public const string Cancelled = "adjustments.cancelled";

    /// <summary>Datos auditables de una solicitud.</summary>
    internal static Dictionary<string, object?> Values(SaleAdjustment adjustment) => new()
    {
        ["saleId"] = adjustment.SaleId,
        ["saleItemId"] = adjustment.SaleItemId,
        ["adjustmentType"] = adjustment.AdjustmentType,
        ["quantity"] = adjustment.Quantity,
        ["amount"] = adjustment.Amount.Amount,
        ["restock"] = adjustment.Restock,
        ["reason"] = adjustment.Reason,
        ["status"] = adjustment.Status,
    };

    /// <summary>Datos auditables de una confirmación, con su asiento y sus retornos, si los generó.</summary>
    internal static Dictionary<string, object?> Confirmation(AdjustmentConfirmation confirmation) =>
        new(Values(confirmation.Adjustment))
        {
            ["confirmedAt"] = confirmation.Adjustment.ConfirmedAt,
            ["cashEntryId"] = confirmation.CashEntry?.Id,
            ["cashRegisterSessionId"] = confirmation.CashEntry?.CashRegisterSessionId,
            ["stockMovements"] = SaleAudit.Movements(confirmation.StockMovements),
        };

    /// <summary>Estado de un ajuste.</summary>
    internal static Dictionary<string, object?> Status(AdjustmentStatus status) => new()
    {
        ["status"] = status,
    };

    /// <summary>Evento sobre un ajuste.</summary>
    internal static AuditEntry On(string eventType, long adjustmentId) =>
        new(eventType, AdjustmentEntity, adjustmentId);
}
