using BuenaOnda.Application.Catalog;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Inventory;

public sealed class RecipeQueries(IMenuItemRepository menuItems, IRecipeRepository recipes)
{
    public async Task<Result<RecipeDetails>> GetAsync(
        long menuItemId,
        CancellationToken cancellationToken = default)
    {
        if (await menuItems.FindAsync(menuItemId, cancellationToken) is null)
        {
            return CatalogErrors.MenuItemNotFound;
        }

        return RecipeDetails.From(await recipes.GetAsync(menuItemId, cancellationToken));
    }
}
