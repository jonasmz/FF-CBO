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

    /// <summary>Estado de un ajuste.</summary>
    internal static Dictionary<string, object?> Status(AdjustmentStatus status) => new()
    {
        ["status"] = status,
    };

    /// <summary>Evento sobre un ajuste.</summary>
    internal static AuditEntry On(string eventType, long adjustmentId) =>
        new(eventType, AdjustmentEntity, adjustmentId);
}
