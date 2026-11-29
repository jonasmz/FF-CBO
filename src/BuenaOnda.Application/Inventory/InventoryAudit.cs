using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>
/// Eventos de auditoría del módulo de inventario.
/// </summary>
public static class InventoryAudit
{
    public const string IngredientEntity = "ingredient";

    public const string RecipeEntity = "recipe";

    public const string IngredientCreated = "inventory.ingredient_created";
    public const string IngredientUpdated = "inventory.ingredient_updated";
    public const string WasteRecorded = "inventory.waste_recorded";
    public const string AdjustmentRecorded = "inventory.adjustment_recorded";
    public const string RecipeChanged = "inventory.recipe_changed";

    /// <summary>Datos auditables de un ingrediente.</summary>
    internal static Dictionary<string, object?> Values(Ingredient ingredient) => new()
    {
        ["name"] = ingredient.Name,
        ["baseUnit"] = ingredient.BaseUnit,
        ["unitPrice"] = ingredient.UnitPrice,
        ["isActive"] = ingredient.IsActive,
    };

    /// <summary>Datos auditables de un movimiento y el saldo que dejó.</summary>
    internal static Dictionary<string, object?> Values(StockMovement movement, Quantity stockQuantity) => new()
    {
        ["movementId"] = movement.Id,
        ["quantityDelta"] = movement.QuantityDelta.Value,
        ["unitCost"] = movement.UnitCost,
        ["reason"] = movement.Reason,
        ["stockQuantity"] = stockQuantity.Value,
    };

    /// <summary>Datos auditables de una receta.</summary>
    internal static Dictionary<string, object?> Values(Recipe recipe) => new()
    {
        ["items"] = recipe.Items
            .Select(item => new Dictionary<string, object?>
            {
                ["ingredientId"] = item.IngredientId,
                ["quantityRequired"] = item.QuantityRequired.Value,
            })
            .ToList(),
    };

    /// <summary>Evento sobre la receta de un producto, identificada por él.</summary>
    internal static AuditEntry OnRecipe(string eventType, long menuItemId) =>
        new(eventType, RecipeEntity, menuItemId);

    /// <summary>Evento sobre un ingrediente.</summary>
    internal static AuditEntry OnIngredient(string eventType, long ingredientId) =>
        new(eventType, IngredientEntity, ingredientId);
}
