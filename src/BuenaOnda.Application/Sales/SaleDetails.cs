using System.Globalization;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>Línea de una venta.</summary>
public sealed record SaleItemDetails(
    long Id,
    long MenuItemId,
    string ItemName,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotalAmount,
    string? Notes);

/// <summary>Descuento aplicado a una venta.</summary>
public sealed record SaleDiscountDetails(long DiscountId, string Name, decimal AppliedAmount);

/// <summary>
/// Venta con sus líneas y descuentos.
/// </summary>
public sealed record SaleDetails(
    long Id,
    SaleType SaleType,
    SaleStatus Status,
    long? TableId,
    long? EmployeeId,
    long CreatedByUserId,
    decimal SubtotalAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    string? Notes,
    DateTimeOffset OpenedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CancelledAt,
    string? CancellationReason,
    DateTimeOffset UpdatedAt,
    string Version,
    IReadOnlyList<SaleItemDetails> Items,
    IReadOnlyList<SaleDiscountDetails> Discounts)
{
    /// <param name="sale">Venta ya guardada, con sus líneas y descuentos.</param>
    public static SaleDetails From(Sale sale) => new(
        sale.Id,
        sale.SaleType,
        sale.Status,
        sale.TableId,
        sale.EmployeeId,
        sale.CreatedByUserId.Value,
        sale.SubtotalAmount.Amount,
        sale.DiscountAmount.Amount,
        sale.TotalAmount.Amount,
        sale.Notes,
        sale.OpenedAt,
        sale.CompletedAt,
        sale.CancelledAt,
        sale.CancellationReason,
        sale.UpdatedAt,
        sale.Version.ToString(CultureInfo.InvariantCulture),
        [
            .. sale.Items.Select(item => new SaleItemDetails(
                item.Id,
                item.MenuItemId,
                item.ItemName,
                item.Quantity,
                item.UnitPrice.Amount,
                item.LineTotalAmount.Amount,
                item.Notes)),
        ],
        [
            .. sale.Discounts.Select(applied => new SaleDiscountDetails(
                applied.DiscountId,
                applied.Discount.Name,
                applied.AppliedAmount.Amount)),
        ]);
}
