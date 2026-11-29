using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

public interface IRecipeRepository
{
    /// <summary>Receta del producto; vacía si no tiene.</summary>
    Task<Recipe> GetAsync(long menuItemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Como <see cref="GetAsync"/>; además, hasta que termine la transacción ninguna otra puede bloquear ni
    /// reemplazar la receta de ese producto. Requiere una transacción.
    /// </summary>
    Task<Recipe> LockAsync(long menuItemId, CancellationToken cancellationToken = default);

    /// <summary>Reemplaza de inmediato la receta guardada, dentro de la transacción en curso.</summary>
    Task ReplaceAsync(Recipe recipe, CancellationToken cancellationToken = default);

    Task<bool> UsesIngredientAsync(long ingredientId, CancellationToken cancellationToken = default);
}
