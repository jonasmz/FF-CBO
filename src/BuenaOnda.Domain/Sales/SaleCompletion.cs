using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Lo que genera completar una venta: sus asientos de caja y los consumos de stock. Lo crea
/// <see cref="Sale.Complete"/>.
/// </summary>
public sealed class SaleCompletion
{
    private SaleCompletion(
        CashEntry cashEntry,
        IReadOnlyList<CashEntry> adjustmentEntries,
        IReadOnlyList<StockMovement> stockMovements)
    {
        CashEntry = cashEntry;
        AdjustmentEntries = adjustmentEntries;
        StockMovements = stockMovements;
    }

    /// <summary>Asiento de venta por el total.</summary>
    public CashEntry CashEntry { get; }

    /// <summary>Un asiento negativo por cada ajuste confirmado antes de completar.</summary>
    public IReadOnlyList<CashEntry> AdjustmentEntries { get; }

    /// <summary>Un movimiento por línea e ingrediente de su receta, en el orden de las líneas.</summary>
    public IReadOnlyList<StockMovement> StockMovements { get; }

    internal static Result<SaleCompletion> For(
        Sale sale,
        CashRegisterSession session,
        IReadOnlyCollection<Recipe> recipes,
        IReadOnlyCollection<Ingredient> ingredients,
        UserId userId,
        long? employeeId,
        DateTimeOffset now)
    {
        var recipesByProduct = recipes.ToDictionary(recipe => recipe.MenuItemId);
        var ingredientsById = ingredients.ToDictionary(ingredient => ingredient.Id);
        var movements = new List<StockMovement>();

        foreach (var item in sale.Items)
        {
            // Sin su receta no se sabe qué consume la línea: omitirla dejaría el stock mal.
            if (!recipesByProduct.TryGetValue(item.MenuItemId, out var recipe))
            {
                throw new ArgumentException("Falta la receta de un producto vendido.", nameof(recipes));
            }

            // Lo anulado con reposición no se consume.
            foreach (var consumption in recipe.ConsumptionFor(sale.ConsumedUnits(item.Id)))
            {
                if (!ingredientsById.TryGetValue(consumption.IngredientId, out var ingredient))
                {
                    throw new ArgumentException("Falta un ingrediente de una receta.", nameof(ingredients));
                }

                if (consumption.Quantity.Value > StockMovement.MaxQuantity)
                {
                    return InventoryErrors.StockOutOfRange;
                }

                movements.Add(StockMovement.Consumption(
                    item, ingredient, consumption.Quantity, userId, employeeId, now));
            }
        }

        return new SaleCompletion(
            CashEntry.ForSale(session.Id, sale.Id, sale.TotalAmount, userId, now),
            [
                .. sale.Adjustments
                    .Where(adjustment => adjustment.Status == AdjustmentStatus.Confirmed)
                    .Select(adjustment => CashEntry.ForAdjustment(session.Id, adjustment, userId, now)),
            ],
            movements);
    }
}
