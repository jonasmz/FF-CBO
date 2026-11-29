using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>Receta de un producto.</summary>
public sealed record RecipeDetails(long MenuItemId, IReadOnlyList<RecipeItemDetails> Items)
{
    public static RecipeDetails From(Recipe recipe) => new(
        recipe.MenuItemId,
        [
            .. recipe.Items.Select(item =>
                new RecipeItemDetails(item.IngredientId, item.QuantityRequired.Value)),
        ]);
}

/// <summary>Ingrediente de una receta; la cantidad está en su unidad base.</summary>
public sealed record RecipeItemDetails(long IngredientId, decimal QuantityRequired);
