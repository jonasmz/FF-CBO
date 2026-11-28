using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>
/// Consulta de ingredientes, activos e inactivos.
/// </summary>
public sealed class IngredientQueries(IIngredientRepository ingredients)
{
    public async Task<Page<IngredientDetails>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await ingredients.ListAsync(page, cancellationToken);

        return new Page<IngredientDetails>([.. found.Items.Select(IngredientDetails.From)], found.Total);
    }

    public async Task<Result<IngredientDetails>> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        var ingredient = await ingredients.FindAsync(id, cancellationToken);

        return ingredient is null ? InventoryErrors.IngredientNotFound : IngredientDetails.From(ingredient);
    }
}
