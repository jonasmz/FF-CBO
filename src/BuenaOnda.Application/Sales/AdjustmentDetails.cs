using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Anulación o cortesía de una venta.
/// </summary>
public sealed record AdjustmentDetails(
    long Id,
    long SaleId,
    long? SaleItemId,
    AdjustmentType AdjustmentType,
    decimal? Quantity,
    decimal Amount,
    bool Restock,
    string Reason,
    AdjustmentStatus Status,
    long CreatedByUserId,
    long? ConfirmedByUserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? CancelledAt)
{
    /// <param name="adjustment">Ajuste ya guardado.</param>
    public static AdjustmentDetails From(SaleAdjustment adjustment) => new(
        adjustment.Id,
        adjustment.SaleId,
        adjustment.SaleItemId,
        adjustment.AdjustmentType,
        adjustment.Quantity,
        adjustment.Amount.Amount,
        adjustment.Restock,
        adjustment.Reason,
        adjustment.Status,
        adjustment.CreatedByUserId.Value,
        adjustment.ConfirmedByUserId?.Value,
        adjustment.CreatedAt,
        adjustment.ConfirmedAt,
        adjustment.CancelledAt);
}
