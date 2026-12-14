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
    string? Notes,
    long? SaleComboId);

/// <summary>Combo de una venta: el total de sus líneas, su descuento y lo que cobra.</summary>
public sealed record SaleComboDetails(
    long SaleComboId,
    long ComboId,
    string Name,
    int Quantity,
    decimal ListAmount,
    decimal DiscountAmount,
    decimal TotalAmount);

/// <summary>Descuento aplicado a una venta.</summary>
public sealed record SaleDiscountDetails(long DiscountId, string Name, decimal AppliedAmount);

/// <summary>Cobro de una venta.</summary>
public sealed record PaymentDetails(
    long Id,
    long PaymentMethodId,
    long CashRegisterSessionId,
    decimal Amount,
    string? Reference,
    long RecordedByUserId,
    DateTimeOffset PaidAt);

/// <summary>
/// Venta con sus líneas, descuentos y cobros.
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
    decimal PaidAmount,
    decimal BalanceAmount,
    string? Notes,
    DateTimeOffset OpenedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CancelledAt,
    string? CancellationReason,
    DateTimeOffset UpdatedAt,
    string Version,
    IReadOnlyList<SaleItemDetails> Items,
    IReadOnlyList<SaleComboDetails> Combos,
    IReadOnlyList<SaleDiscountDetails> Discounts,
    IReadOnlyList<PaymentDetails> Payments)
{
    /// <param name="sale">Venta ya guardada, con sus líneas, descuentos, cobros y ajustes.</param>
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
        sale.PaidAmount.Amount,
        sale.BalanceAmount.Amount,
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
                item.Notes,
                item.SaleComboId)),
        ],
        [
            .. sale.Combos.Select(saleCombo =>
            {
                var listAmount = sale.ItemsOf(saleCombo).Sum(item => item.LineTotalAmount.Amount);
                return new SaleComboDetails(
                    saleCombo.Id,
                    saleCombo.ComboId,
                    saleCombo.ComboName,
                    saleCombo.Quantity,
                    listAmount,
                    saleCombo.DiscountAmount.Amount,
                    listAmount - saleCombo.DiscountAmount.Amount);
            }),
        ],
        [
            .. sale.Discounts.Select(applied => new SaleDiscountDetails(
                applied.DiscountId,
                applied.Discount.Name,
                applied.AppliedAmount.Amount)),
        ],
        [
            .. sale.Payments.Select(payment => new PaymentDetails(
                payment.Id,
                payment.PaymentMethodId,
                payment.CashRegisterSessionId,
                payment.Amount.Amount,
                payment.Reference,
                payment.RecordedByUserId.Value,
                payment.PaidAt)),
        ]);
}
