using System.Globalization;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>
/// Datos de un ingrediente.
/// </summary>
public sealed record IngredientDetails(
    long Id,
    string Name,
    string BaseUnit,
    decimal UnitPrice,
    decimal StockQuantity,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    /// <param name="ingredient">Ingrediente ya guardado.</param>
    public static IngredientDetails From(Ingredient ingredient) => new(
        ingredient.Id,
        ingredient.Name,
        ingredient.BaseUnit,
        ingredient.UnitPrice,
        ingredient.StockQuantity.Value,
        ingredient.IsActive,
        ingredient.CreatedAt,
        ingredient.UpdatedAt,
        ingredient.Version.ToString(CultureInfo.InvariantCulture));
}
