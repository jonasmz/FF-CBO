using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Eventos de auditoría del módulo de compras.
/// </summary>
public static class PurchasingAudit
{
    public const string SupplierEntity = "supplier";

    public const string PurchaseOrderEntity = "purchase_order";

    public const string SupplierChanged = "purchases.supplier_changed";
    public const string PurchaseOrderCreated = "purchases.created";
    public const string PurchaseOrderOrdered = "purchases.ordered";
    public const string PurchaseOrderReceived = "purchases.received";
    public const string PurchaseOrderCancelled = "purchases.cancelled";

    /// <summary>Datos auditables de un proveedor.</summary>
    internal static Dictionary<string, object?> Values(Supplier supplier) => new()
    {
        ["name"] = supplier.Name,
        ["contactName"] = supplier.ContactName,
        ["phone"] = supplier.Phone,
        ["email"] = supplier.Email,
        ["address"] = supplier.Address,
        ["isActive"] = supplier.IsActive,
    };

    /// <summary>Evento sobre un proveedor.</summary>
    internal static AuditEntry OnSupplier(string eventType, long supplierId) =>
        new(eventType, SupplierEntity, supplierId);

    /// <summary>Datos auditables de una orden de compra y sus líneas.</summary>
    internal static Dictionary<string, object?> Values(PurchaseOrder order) => new()
    {
        ["supplierId"] = order.SupplierId,
        ["orderNumber"] = order.OrderNumber,
        ["orderDate"] = order.OrderDate,
        ["status"] = order.Status,
        ["totalAmount"] = order.TotalAmount.Amount,
        ["notes"] = order.Notes,
        ["items"] = order.Items
            .Select(item => new Dictionary<string, object?>
            {
                ["ingredientId"] = item.IngredientId,
                ["quantity"] = item.Quantity.Value,
                ["unitPrice"] = item.UnitPrice,
                ["lineTotalAmount"] = item.LineTotalAmount.Amount,
            })
            .ToList(),
    };

    /// <summary>Stock y costo de los ingredientes que cambia una recepción.</summary>
    internal static List<Dictionary<string, object?>> Balances(IEnumerable<Ingredient> ingredients) =>
    [
        .. ingredients
            .OrderBy(ingredient => ingredient.Id)
            .Select(ingredient => new Dictionary<string, object?>
            {
                ["ingredientId"] = ingredient.Id,
                ["stockQuantity"] = ingredient.StockQuantity.Value,
                ["unitPrice"] = ingredient.UnitPrice,
            }),
    ];

    /// <summary>Evento sobre una orden de compra.</summary>
    internal static AuditEntry OnPurchaseOrder(string eventType, long purchaseOrderId) =>
        new(eventType, PurchaseOrderEntity, purchaseOrderId);
}
