using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Catalog;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Eventos de auditoría del módulo de catálogo.
/// </summary>
public static class CatalogAudit
{
    public const string CategoryEntity = "category";

    public const string CategoryCreated = "categories.created";
    public const string CategoryUpdated = "categories.updated";
    public const string CategoryDeactivated = "categories.deactivated";

    public const string MenuItemEntity = "menu_item";

    public const string MenuItemCreated = "menu_items.created";
    public const string MenuItemUpdated = "menu_items.updated";
    public const string MenuItemDeactivated = "menu_items.deactivated";
    public const string PriceChanged = "catalog.price_changed";

    public const string ComboEntity = "combo";

    public const string ComboCreated = "combos.created";
    public const string ComboChanged = "combos.changed";

    public const string TableEntity = "dining_table";

    public const string TableCreated = "tables.created";
    public const string TableUpdated = "tables.updated";
    public const string TableDeactivated = "tables.deactivated";

    /// <summary>Datos auditables de una categoría.</summary>
    internal static Dictionary<string, object?> Values(Category category) => new()
    {
        ["name"] = category.Name,
        ["description"] = category.Description,
        ["isActive"] = category.IsActive,
    };

    /// <summary>Evento sobre una categoría.</summary>
    internal static AuditEntry OnCategory(string eventType, long categoryId) =>
        new(eventType, CategoryEntity, categoryId);

    /// <summary>Datos auditables de un producto.</summary>
    internal static Dictionary<string, object?> Values(MenuItem item) => new()
    {
        ["categoryId"] = item.CategoryId,
        ["sku"] = item.Sku,
        ["name"] = item.Name,
        ["description"] = item.Description,
        ["price"] = item.Price.Amount,
        ["isAvailable"] = item.IsAvailable,
    };

    /// <summary>Evento sobre un producto.</summary>
    internal static AuditEntry OnMenuItem(string eventType, long menuItemId) =>
        new(eventType, MenuItemEntity, menuItemId);

    /// <summary>Datos auditables de una mesa.</summary>
    internal static Dictionary<string, object?> Values(DiningTable table) => new()
    {
        ["tableNumber"] = table.TableNumber,
        ["name"] = table.Name,
        ["capacity"] = table.Capacity,
        ["isActive"] = table.IsActive,
    };

    /// <summary>Evento sobre una mesa.</summary>
    internal static AuditEntry OnTable(string eventType, long tableId) =>
        new(eventType, TableEntity, tableId);

    /// <summary>Datos auditables de un combo.</summary>
    internal static Dictionary<string, object?> Values(Combo combo) => new()
    {
        ["name"] = combo.Name,
        ["description"] = combo.Description,
        ["discountType"] = combo.DiscountType,
        ["discountValue"] = combo.DiscountValue,
        ["isActive"] = combo.IsActive,
        ["items"] = combo.Items
            .Select(item => new Dictionary<string, object?>
            {
                ["menuItemId"] = item.MenuItemId,
                ["quantity"] = item.Quantity,
            })
            .ToList(),
    };

    /// <summary>Evento sobre un combo.</summary>
    internal static AuditEntry OnCombo(string eventType, long comboId) => new(eventType, ComboEntity, comboId);
}
