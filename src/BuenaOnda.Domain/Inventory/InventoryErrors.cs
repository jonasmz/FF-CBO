using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Inventory;

public static class InventoryErrors
{
    public static readonly DomainError IngredientNotFound = DomainError.NotFound(
        "ingredients.not_found",
        "El ingrediente no existe.");

    public static readonly DomainError IngredientModified = DomainError.Conflict(
        "ingredients.modified",
        "El ingrediente cambió desde que se leyó. Vuelva a consultarlo e intente de nuevo.");

    public static readonly DomainError IngredientNameTaken = DomainError.Conflict(
        "ingredients.name_taken",
        "Ya existe un ingrediente con ese nombre.");

    public static readonly DomainError InvalidIngredientName = DomainError.Validation(
        "ingredients.invalid_name",
        $"El nombre es obligatorio y no puede superar los {Ingredient.NameMaxLength} caracteres.");

    public static readonly DomainError InvalidBaseUnit = DomainError.Validation(
        "ingredients.invalid_base_unit",
        $"La unidad base es obligatoria y no puede superar los {Ingredient.BaseUnitMaxLength} caracteres.");

    public static readonly DomainError InvalidUnitPrice = DomainError.Validation(
        "ingredients.invalid_unit_price",
        "El costo unitario debe estar entre 0 y 9999999999,9999.");

    public static readonly DomainError BaseUnitLocked = DomainError.BusinessRule(
        "ingredients.base_unit_locked",
        "La unidad base no se puede cambiar: el ingrediente tiene movimientos de stock, está en una receta o "
        + "figura en una orden de compra pendiente.");

    public static readonly DomainError IngredientInactive = DomainError.BusinessRule(
        "ingredients.inactive",
        "El ingrediente está inactivo y no admite movimientos, recetas ni compras.");

    public static readonly DomainError StockOutOfRange = DomainError.BusinessRule(
        "ingredients.stock_out_of_range",
        "El movimiento deja el stock fuera del rango admitido.");

    public static readonly DomainError InvalidWasteQuantity = DomainError.Validation(
        "stock_movements.invalid_quantity",
        "La cantidad de la merma debe ser mayor que 0 y no superar 9999999999,9999.");

    public static readonly DomainError InvalidAdjustmentQuantity = DomainError.Validation(
        "stock_movements.invalid_quantity_delta",
        "La cantidad del ajuste no puede ser 0 ni superar 9999999999,9999 en ningún sentido.");

    public static readonly DomainError InvalidReason = DomainError.Validation(
        "stock_movements.invalid_reason",
        $"El motivo es obligatorio y no puede superar los {StockMovement.ReasonMaxLength} caracteres.");

    public static readonly DomainError InvalidRecipeQuantity = DomainError.Validation(
        "recipes.invalid_quantity",
        "Las cantidades de la receta deben ser mayores que 0 y no superar 9999999999,9999.");

    public static readonly DomainError DuplicateRecipeIngredient = DomainError.Validation(
        "recipes.duplicate_ingredient",
        "La receta no puede repetir ingredientes.");
}
