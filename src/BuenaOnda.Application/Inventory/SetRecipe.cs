using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>
/// Reemplaza la receta completa de un producto. Repetir la actual no produce cambios.
/// </summary>
public sealed class SetRecipe(
    IMenuItemRepository menuItems,
    IRecipeRepository recipes,
    IStockLedger ledger,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    /// <param name="menuItemId">Producto.</param>
    /// <param name="items">Ingredientes y cantidades; vacía para dejarlo sin receta.</param>
    /// <param name="cancellationToken">Cancelación de la operación.</param>
    public Task<Result<RecipeDetails>> ExecuteAsync(
        long menuItemId,
        IReadOnlyCollection<RecipeItemDetails> items,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<RecipeDetails>(
            async token =>
            {
                if (await menuItems.FindAsync(menuItemId, token) is null)
                {
                    return CatalogErrors.MenuItemNotFound;
                }

                // Los reemplazos simultáneos de un producto se ordenan; si no, podrían mezclarse.
                var current = await recipes.LockAsync(menuItemId, token);

                // Bloqueados: no pueden desactivarse ni cambiar de unidad mientras se guarda la receta.
                var ingredients = (await ledger.LockManyAsync([.. items.Select(item => item.IngredientId)], token))
                    .ToDictionary(ingredient => ingredient.Id);

                var lines = new List<RecipeLine>(items.Count);

                foreach (var item in items)
                {
                    if (!ingredients.TryGetValue(item.IngredientId, out var ingredient))
                    {
                        return InventoryErrors.IngredientNotFound;
                    }

                    lines.Add(new RecipeLine(ingredient, item.QuantityRequired));
                }

                var created = Recipe.Create(menuItemId, lines, timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created.Error;
                }

                var recipe = created.Value;

                if (recipe.HasSameQuantities(current))
                {
                    return RecipeDetails.From(current);
                }

                await recipes.ReplaceAsync(recipe, token);

                audit.Write(InventoryAudit.OnRecipe(InventoryAudit.RecipeChanged, menuItemId) with
                {
                    OldValues = InventoryAudit.Values(current),
                    NewValues = InventoryAudit.Values(recipe),
                });

                return RecipeDetails.From(recipe);
            },
            cancellationToken);
}
