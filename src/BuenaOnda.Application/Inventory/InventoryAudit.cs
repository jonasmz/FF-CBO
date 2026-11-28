using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>
/// Eventos de auditoría del módulo de inventario.
/// </summary>
public static class InventoryAudit
{
    public const string IngredientEntity = "ingredient";

    public const string IngredientCreated = "inventory.ingredient_created";
    public const string IngredientUpdated = "inventory.ingredient_updated";

    /// <summary>Datos auditables de un ingrediente.</summary>
    internal static Dictionary<string, object?> Values(Ingredient ingredient) => new()
    {
        ["name"] = ingredient.Name,
        ["baseUnit"] = ingredient.BaseUnit,
        ["unitPrice"] = ingredient.UnitPrice,
        ["isActive"] = ingredient.IsActive,
    };

    /// <summary>Evento sobre un ingrediente.</summary>
    internal static AuditEntry OnIngredient(string eventType, long ingredientId) =>
        new(eventType, IngredientEntity, ingredientId);
}
