namespace BuenaOnda.Domain.Inventory;

/// <summary>Lo que vuelve al stock de un ingrediente, a partir de su consumo original.</summary>
public sealed record IngredientReturn(StockMovement Consumption, Quantity Quantity);

/// <summary>
/// Reposición del stock de una línea vendida. Se calcula desde sus consumos, nunca desde la receta actual.
/// </summary>
public static class StockReturn
{
    /// <summary>
    /// Por cada ingrediente, <c>consumo original × (cantidad repuesta / cantidad consumida)</c>, redondeado a
    /// cuatro decimales y sin que lo ya devuelto más esto supere el consumo. Omite lo que quede en 0.
    /// </summary>
    /// <param name="lineMovements">Consumos de la línea y retornos anteriores de esos consumos.</param>
    /// <param name="consumedUnits">Cantidad de la línea que consumió stock.</param>
    /// <param name="restockedUnits">Cantidad que se repone ahora.</param>
    public static IReadOnlyList<IngredientReturn> For(
        IReadOnlyCollection<StockMovement> lineMovements,
        decimal consumedUnits,
        decimal restockedUnits)
    {
        ArgumentNullException.ThrowIfNull(lineMovements);

        var returns = new List<IngredientReturn>();

        // Sin consumo no hay nada que devolver.
        if (consumedUnits <= 0m)
        {
            return returns;
        }

        foreach (var consumption in lineMovements
            .Where(movement => movement.MovementType == StockMovementType.Sale)
            .OrderBy(movement => movement.IngredientId))
        {
            var consumed = -consumption.QuantityDelta.Value;
            var returned = lineMovements
                .Where(movement => movement.MovementType == StockMovementType.Return
                    && movement.IngredientId == consumption.IngredientId)
                .Sum(movement => movement.QuantityDelta.Value);
            var proportional = Quantity.From(consumed * restockedUnits / consumedUnits).Value;
            var quantity = Quantity.From(Math.Min(proportional, consumed - returned));

            if (quantity.Value > 0m)
            {
                returns.Add(new IngredientReturn(consumption, quantity));
            }
        }

        return returns;
    }
}
