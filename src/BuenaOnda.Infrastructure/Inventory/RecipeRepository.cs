using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BuenaOnda.Infrastructure.Inventory;

internal sealed class RecipeRepository(BuenaOndaDbContext dbContext) : IRecipeRepository
{
    public async Task<Recipe> GetAsync(long menuItemId, CancellationToken cancellationToken = default)
    {
        var items = await dbContext.Set<RecipeItem>()
            .AsNoTracking()
            .Where(item => item.MenuItemId == menuItemId)
            .ToListAsync(cancellationToken);

        return Recipe.Restore(menuItemId, items);
    }

    public async Task<Recipe> LockAsync(long menuItemId, CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Una receta solo se bloquea dentro de una transacción.");
        }

        // Se bloquea el producto: una receta vacía no tiene filas propias. No cambia su versión.
        await dbContext.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM menu_items WHERE id = {menuItemId} FOR NO KEY UPDATE",
            cancellationToken);

        return await GetAsync(menuItemId, cancellationToken);
    }

    public async Task ReplaceAsync(Recipe recipe, CancellationToken cancellationToken = default)
    {
        await dbContext.Set<RecipeItem>()
            .Where(item => item.MenuItemId == recipe.MenuItemId)
            .ExecuteDeleteAsync(cancellationToken);

        dbContext.AddRange(recipe.Items);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> UsesIngredientAsync(long ingredientId, CancellationToken cancellationToken = default) =>
        dbContext.Set<RecipeItem>().AnyAsync(
            item => item.IngredientId == ingredientId,
            cancellationToken);
}
