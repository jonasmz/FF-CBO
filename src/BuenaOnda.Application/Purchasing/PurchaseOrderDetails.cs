using System.Globalization;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Cabecera de una orden de compra.
/// </summary>
public sealed record PurchaseOrderSummary(
    long Id,
    long SupplierId,
    string? OrderNumber,
    DateOnly OrderDate,
    PurchaseOrderStatus Status,
    decimal TotalAmount,
    string? Notes,
    long CreatedByUserId,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    /// <param name="order">Orden ya guardada.</param>
    public static PurchaseOrderSummary From(PurchaseOrder order) => new(
        order.Id,
        order.SupplierId,
        order.OrderNumber,
        order.OrderDate,
        order.Status,
        order.TotalAmount.Amount,
        order.Notes,
        order.CreatedByUserId.Value,
        order.ReceivedAt,
        order.CreatedAt,
        order.UpdatedAt,
        order.Version.ToString(CultureInfo.InvariantCulture));
}

/// <summary>Línea de una orden de compra.</summary>
public sealed record PurchaseOrderItemDetails(
    long Id,
    long IngredientId,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotalAmount);

/// <summary>
/// Orden de compra con sus líneas.
/// </summary>
public sealed record PurchaseOrderDetails(
    PurchaseOrderSummary Header,
    IReadOnlyList<PurchaseOrderItemDetails> Items)
{
    /// <param name="order">Orden ya guardada, con sus líneas.</param>
    public static PurchaseOrderDetails From(PurchaseOrder order) => new(
        PurchaseOrderSummary.From(order),
        [
            .. order.Items.Select(item => new PurchaseOrderItemDetails(
                item.Id,
                item.IngredientId,
                item.Quantity.Value,
                item.UnitPrice,
                item.LineTotalAmount.Amount)),
        ]);
}
