using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Eventos de auditoría del módulo de ventas.
/// </summary>
public static class SaleAudit
{
    public const string SaleEntity = "sale";

    public const string DiscountEntity = "discount";

    public const string Opened = "sales.opened";
    public const string ItemAdded = "sales.item_added";
    public const string ItemChanged = "sales.item_changed";
    public const string ItemRemoved = "sales.item_removed";
    public const string DiscountApplied = "sales.discount_applied";
    public const string DiscountRemoved = "sales.discount_removed";
    public const string ComboAdded = "sales.combo_added";
    public const string ComboChanged = "sales.combo_changed";
    public const string ComboRemoved = "sales.combo_removed";
    public const string PaymentRecorded = "sales.payment_recorded";
    public const string Completed = "sales.completed";
    public const string Cancelled = "sales.cancelled";
    public const string DiscountChanged = "discounts.changed";

    /// <summary>Datos auditables de la apertura de una venta.</summary>
    internal static Dictionary<string, object?> Values(Sale sale) => new()
    {
        ["saleType"] = sale.SaleType,
        ["status"] = sale.Status,
        ["tableId"] = sale.TableId,
        ["employeeId"] = sale.EmployeeId,
        ["notes"] = sale.Notes,
    };

    /// <summary>Totales de una venta.</summary>
    internal static Dictionary<string, object?> Totals(Sale sale) => new()
    {
        ["saleDiscountAmount"] = sale.DiscountAmount.Amount,
        ["saleTotalAmount"] = sale.TotalAmount.Amount,
    };

    /// <summary>Datos auditables de un descuento aplicado, con los totales de la venta.</summary>
    internal static Dictionary<string, object?> Values(SaleDiscount applied, Sale sale) => new(Totals(sale))
    {
        ["discountId"] = applied.DiscountId,
        ["appliedAmount"] = applied.AppliedAmount.Amount,
    };

    /// <summary>Datos auditables de un combo de la venta y sus líneas, con los totales de la venta.</summary>
    internal static Dictionary<string, object?> Values(SaleCombo saleCombo, Sale sale) => new(Totals(sale))
    {
        ["saleComboId"] = saleCombo.Id,
        ["comboId"] = saleCombo.ComboId,
        ["comboName"] = saleCombo.ComboName,
        ["quantity"] = saleCombo.Quantity,
        ["discountType"] = saleCombo.DiscountType,
        ["discountValue"] = saleCombo.DiscountValue,
        ["discountAmount"] = saleCombo.DiscountAmount.Amount,
        ["items"] = sale.ItemsOf(saleCombo)
            .Select(item => new Dictionary<string, object?>
            {
                ["itemId"] = item.Id,
                ["menuItemId"] = item.MenuItemId,
                ["quantity"] = item.Quantity,
                ["unitPrice"] = item.UnitPrice.Amount,
                ["lineTotalAmount"] = item.LineTotalAmount.Amount,
            })
            .ToList(),
    };

    /// <summary>Datos auditables de un cobro, con lo cobrado y el saldo de la venta.</summary>
    internal static Dictionary<string, object?> Values(Payment payment, Sale sale) => new()
    {
        ["paymentId"] = payment.Id,
        ["paymentMethodId"] = payment.PaymentMethodId,
        ["cashRegisterSessionId"] = payment.CashRegisterSessionId,
        ["amount"] = payment.Amount.Amount,
        ["reference"] = payment.Reference,
        ["salePaidAmount"] = sale.PaidAmount.Amount,
        ["saleBalanceAmount"] = sale.BalanceAmount.Amount,
    };

    /// <summary>
    /// Estado de una venta y stock de los ingredientes que consume; una vez completada, también sus asientos y
    /// sus movimientos.
    /// </summary>
    internal static Dictionary<string, object?> Completion(
        Sale sale,
        IEnumerable<Ingredient> ingredients,
        SaleCompletion? completion = null)
    {
        var values = new Dictionary<string, object?>(Totals(sale))
        {
            ["status"] = sale.Status,
            ["ingredients"] = ingredients
                .OrderBy(ingredient => ingredient.Id)
                .Select(ingredient => new Dictionary<string, object?>
                {
                    ["ingredientId"] = ingredient.Id,
                    ["stockQuantity"] = ingredient.StockQuantity.Value,
                })
                .ToList(),
        };

        if (completion is null)
        {
            return values;
        }

        values["completedAt"] = sale.CompletedAt;
        values["cashEntryId"] = completion.CashEntry.Id;
        values["cashRegisterSessionId"] = completion.CashEntry.CashRegisterSessionId;
        values["adjustmentEntries"] = completion.AdjustmentEntries
            .Select(entry => new Dictionary<string, object?>
            {
                ["cashEntryId"] = entry.Id,
                ["adjustmentId"] = entry.SaleAdjustmentId,
                ["amount"] = entry.Amount.Amount,
            })
            .ToList();
        values["stockMovements"] = Movements(completion.StockMovements);
        return values;
    }

    /// <summary>Movimientos de stock generados por una venta o sus ajustes.</summary>
    internal static List<Dictionary<string, object?>> Movements(IEnumerable<StockMovement> movements) =>
    [
        .. movements.Select(movement => new Dictionary<string, object?>
        {
            ["movementId"] = movement.Id,
            ["saleItemId"] = movement.SaleItemId,
            ["ingredientId"] = movement.IngredientId,
            ["quantityDelta"] = movement.QuantityDelta.Value,
            ["unitCost"] = movement.UnitCost,
        }),
    ];

    /// <summary>Estado de una venta.</summary>
    internal static Dictionary<string, object?> Status(Sale sale) => new()
    {
        ["status"] = sale.Status,
    };

    /// <summary>Datos auditables de una cancelación.</summary>
    internal static Dictionary<string, object?> Cancellation(Sale sale) => new(Status(sale))
    {
        ["cancelledAt"] = sale.CancelledAt,
        ["cancellationReason"] = sale.CancellationReason,
    };

    /// <summary>Datos auditables de un descuento.</summary>
    internal static Dictionary<string, object?> Values(Discount discount) => new()
    {
        ["name"] = discount.Name,
        ["discountType"] = discount.DiscountType,
        ["value"] = discount.Value,
        ["startDate"] = discount.StartDate,
        ["endDate"] = discount.EndDate,
        ["isActive"] = discount.IsActive,
    };

    /// <summary>Datos auditables de una línea, con los totales de la venta que la contiene.</summary>
    internal static Dictionary<string, object?> Values(SaleItem item, Sale sale) => new(Totals(sale))
    {
        ["itemId"] = item.Id,
        ["menuItemId"] = item.MenuItemId,
        ["itemName"] = item.ItemName,
        ["quantity"] = item.Quantity,
        ["unitPrice"] = item.UnitPrice.Amount,
        ["lineTotalAmount"] = item.LineTotalAmount.Amount,
        ["notes"] = item.Notes,
    };

    /// <summary>Evento sobre una venta.</summary>
    internal static AuditEntry OnSale(string eventType, long saleId) => new(eventType, SaleEntity, saleId);

    /// <summary>Alta o cambio de un descuento.</summary>
    internal static AuditEntry OnDiscount(long discountId) => new(DiscountChanged, DiscountEntity, discountId);
}
