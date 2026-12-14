using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Catalog;

public static class CatalogErrors
{
    public static readonly DomainError CategoryNotFound = DomainError.NotFound(
        "categories.not_found",
        "La categoría no existe.");

    public static readonly DomainError CategoryModified = DomainError.Conflict(
        "categories.modified",
        "La categoría cambió desde que se leyó. Vuelva a consultarla e intente de nuevo.");

    public static readonly DomainError CategoryNameTaken = DomainError.Conflict(
        "categories.name_taken",
        "Ya existe una categoría con ese nombre.");

    public static readonly DomainError InvalidCategoryName = DomainError.Validation(
        "categories.invalid_name",
        $"El nombre es obligatorio y no puede superar los {Category.NameMaxLength} caracteres.");

    public static readonly DomainError InvalidCategoryDescription = DomainError.Validation(
        "categories.invalid_description",
        $"La descripción no puede superar los {Category.DescriptionMaxLength} caracteres.");

    public static readonly DomainError CategoryInactive = DomainError.BusinessRule(
        "categories.inactive",
        "La categoría está inactiva y no admite productos.");

    public static readonly DomainError MenuItemNotFound = DomainError.NotFound(
        "menu_items.not_found",
        "El producto no existe.");

    public static readonly DomainError MenuItemModified = DomainError.Conflict(
        "menu_items.modified",
        "El producto cambió desde que se leyó. Vuelva a consultarlo e intente de nuevo.");

    public static readonly DomainError MenuItemSkuTaken = DomainError.Conflict(
        "menu_items.sku_taken",
        "Ya existe un producto con ese SKU.");

    public static readonly DomainError InvalidMenuItemImage = DomainError.Validation(
        "menu_items.invalid_image",
        "La imagen debe ser JPEG, PNG o WebP y no superar los 2 MB.");

    public static readonly DomainError MenuItemImageNotFound = DomainError.NotFound(
        "menu_items.image_not_found",
        "El producto no tiene imagen.");

    public static readonly DomainError InvalidComboImage = DomainError.Validation(
        "combos.invalid_image",
        "La imagen debe ser JPEG, PNG o WebP y no superar los 2 MB.");

    public static readonly DomainError ComboImageNotFound = DomainError.NotFound(
        "combos.image_not_found",
        "El combo no tiene imagen.");

    public static readonly DomainError InvalidMenuItemSku = DomainError.Validation(
        "menu_items.invalid_sku",
        $"El SKU no puede superar los {MenuItem.SkuMaxLength} caracteres.");

    public static readonly DomainError InvalidMenuItemName = DomainError.Validation(
        "menu_items.invalid_name",
        $"El nombre es obligatorio y no puede superar los {MenuItem.NameMaxLength} caracteres.");

    public static readonly DomainError InvalidMenuItemDescription = DomainError.Validation(
        "menu_items.invalid_description",
        $"La descripción no puede superar los {MenuItem.DescriptionMaxLength} caracteres.");

    public static readonly DomainError InvalidMenuItemPrice = DomainError.Validation(
        "menu_items.invalid_price",
        "El precio debe estar entre 0 y 9999999999,99.");

    public static readonly DomainError TableNotFound = DomainError.NotFound(
        "tables.not_found",
        "La mesa no existe.");

    public static readonly DomainError TableInactive = DomainError.BusinessRule(
        "tables.inactive",
        "La mesa está inactiva.");

    public static readonly DomainError TableModified = DomainError.Conflict(
        "tables.modified",
        "La mesa cambió desde que se leyó. Vuelva a consultarla e intente de nuevo.");

    public static readonly DomainError TableNumberTaken = DomainError.Conflict(
        "tables.number_taken",
        "Ya existe una mesa con ese número.");

    public static readonly DomainError InvalidTableNumber = DomainError.Validation(
        "tables.invalid_number",
        "El número de mesa debe ser mayor que 0.");

    public static readonly DomainError InvalidTableName = DomainError.Validation(
        "tables.invalid_name",
        $"El nombre no puede superar los {DiningTable.NameMaxLength} caracteres.");

    public static readonly DomainError InvalidTableCapacity = DomainError.Validation(
        "tables.invalid_capacity",
        $"La capacidad debe estar entre 1 y {DiningTable.MaxCapacity}.");

    public static readonly DomainError ComboNotFound = DomainError.NotFound(
        "combos.not_found",
        "El combo no existe.");

    public static readonly DomainError ComboModified = DomainError.Conflict(
        "combos.modified",
        "El combo cambió desde que se leyó. Vuelva a consultarlo e intente de nuevo.");

    public static readonly DomainError InvalidComboName = DomainError.Validation(
        "combos.invalid_name",
        $"El nombre es obligatorio y no puede superar los {Combo.NameMaxLength} caracteres.");

    public static readonly DomainError InvalidComboDescription = DomainError.Validation(
        "combos.invalid_description",
        $"La descripción no puede superar los {Combo.DescriptionMaxLength} caracteres.");

    public static readonly DomainError InvalidComboDiscountValue = DomainError.Validation(
        "combos.invalid_discount_value",
        "El descuento debe ser mayor que 0; si es un porcentaje, menor que 100.");

    public static readonly DomainError InvalidComboQuantity = DomainError.Validation(
        "combos.invalid_quantity",
        "Cada cantidad debe ser mayor que 0 y no superar 999999999,999.");

    public static readonly DomainError ComboTooFewItems = DomainError.BusinessRule(
        "combos.too_few_items",
        "El combo debe llevar al menos dos unidades en total.");

    public static readonly DomainError ComboDuplicateItem = DomainError.BusinessRule(
        "combos.duplicate_item",
        "Un producto no se repite en el combo: indique su cantidad.");

    public static readonly DomainError ComboDiscountExceedsPrice = DomainError.BusinessRule(
        "combos.discount_exceeds_price",
        "El importe del descuento debe ser menor que el precio de lista del combo.");
}
