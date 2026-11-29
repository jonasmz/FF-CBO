using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Eventos de auditoría del módulo de ventas.
/// </summary>
public static class SaleAudit
{
    public const string SaleEntity = "sale";

    public const string Opened = "sales.opened";
    public const string ItemAdded = "sales.item_added";
    public const string ItemChanged = "sales.item_changed";
    public const string ItemRemoved = "sales.item_removed";

    /// <summary>Datos auditables de la apertura de una venta.</summary>
    internal static Dictionary<string, object?> Values(Sale sale) => new()
    {
        ["saleType"] = sale.SaleType,
        ["status"] = sale.Status,
        ["tableId"] = sale.TableId,
        ["employeeId"] = sale.EmployeeId,
        ["notes"] = sale.Notes,
    };

    /// <summary>Datos auditables de una línea, con el total de la venta que la contiene.</summary>
    internal static Dictionary<string, object?> Values(SaleItem item, Sale sale) => new()
    {
        ["itemId"] = item.Id,
        ["menuItemId"] = item.MenuItemId,
        ["itemName"] = item.ItemName,
        ["quantity"] = item.Quantity,
        ["unitPrice"] = item.UnitPrice.Amount,
        ["lineTotalAmount"] = item.LineTotalAmount.Amount,
        ["notes"] = item.Notes,
        ["saleTotalAmount"] = sale.TotalAmount.Amount,
    };

    /// <summary>Evento sobre una venta.</summary>
    internal static AuditEntry OnSale(string eventType, long saleId) => new(eventType, SaleEntity, saleId);
}
