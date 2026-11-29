using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>
/// Historial de movimientos de stock.
/// </summary>
public sealed class StockMovementQueries(IIngredientRepository ingredients, IStockLedger ledger)
{
    public async Task<Result<Page<StockMovementDetails>>> ListAsync(
        long ingredientId,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        if (await ingredients.FindAsync(ingredientId, cancellationToken) is null)
        {
            return InventoryErrors.IngredientNotFound;
        }

        var found = await ledger.ListAsync(ingredientId, page, cancellationToken);

        return new Page<StockMovementDetails>([.. found.Items.Select(StockMovementDetails.From)], found.Total);
    }
}
