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
}
