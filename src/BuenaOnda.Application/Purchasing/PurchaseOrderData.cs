using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>Ingrediente, cantidad y precio que se piden para una línea.</summary>
public sealed record PurchaseLineData(long IngredientId, decimal Quantity, decimal UnitPrice);

internal static class PurchaseLines
{
    /// <summary>
    /// Líneas con sus ingredientes bloqueados: no pueden desactivarse ni cambiar de unidad mientras se
    /// guarda la orden.
    /// </summary>
    public static async Task<Result<IReadOnlyList<PurchaseLine>>> LoadAsync(
        IStockLedger ledger,
        IReadOnlyCollection<PurchaseLineData> items,
        CancellationToken cancellationToken)
    {
        var ingredients = (await ledger.LockManyAsync(
                [.. items.Select(item => item.IngredientId)], cancellationToken))
            .ToDictionary(ingredient => ingredient.Id);

        var lines = new List<PurchaseLine>(items.Count);

        foreach (var item in items)
        {
            if (!ingredients.TryGetValue(item.IngredientId, out var ingredient))
            {
                return InventoryErrors.IngredientNotFound;
            }

            lines.Add(new PurchaseLine(ingredient, item.Quantity, item.UnitPrice));
        }

        return lines;
    }
}
