using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Inventory;

/// <summary>Ingrediente y cantidad que se piden para una receta.</summary>
public sealed record RecipeLine(Ingredient Ingredient, decimal QuantityRequired);

/// <summary>Cantidad de un ingrediente que consume una venta, en su unidad base y en positivo.</summary>
public sealed record IngredientConsumption(long IngredientId, Quantity Quantity);

/// <summary>
/// Lo que consume un producto. Se reemplaza completa y no guarda versiones (RN-05-10); sin ingredientes,
/// el producto no consume stock (RN-05-11).
/// </summary>
public sealed class Recipe
{
    private Recipe(long menuItemId, IReadOnlyList<RecipeItem> items)
    {
        MenuItemId = menuItemId;
        Items = items;
    }

    public long MenuItemId { get; }

    /// <summary>Ingredientes sin repetir, en orden de identificador.</summary>
    public IReadOnlyList<RecipeItem> Items { get; }

    /// <summary>Receta nueva de un producto.</summary>
    /// <remarks>
    /// Las cantidades se redondean a cuatro decimales. No se repiten ingredientes (RN-05-09) ni se admiten
    /// los inactivos (RN-05-12).
    /// </remarks>
    public static Result<Recipe> Create(
        long menuItemId,
        IReadOnlyCollection<RecipeLine> lines,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var items = new SortedDictionary<long, RecipeItem>();

        foreach (var (ingredient, quantity) in lines)
        {
            if (quantity is <= 0 or > StockMovement.MaxQuantity || Quantity.From(quantity) == Quantity.Zero)
            {
                return InventoryErrors.InvalidRecipeQuantity;
            }

            if (!ingredient.IsActive)
            {
                return InventoryErrors.IngredientInactive;
            }

            var item = new RecipeItem(menuItemId, ingredient.Id, Quantity.From(quantity), now);

            if (!items.TryAdd(ingredient.Id, item))
            {
                return InventoryErrors.DuplicateRecipeIngredient;
            }
        }

        return new Recipe(menuItemId, [.. items.Values]);
    }

    /// <summary>Receta ya guardada de un producto; vacía si no tiene.</summary>
    public static Recipe Restore(long menuItemId, IEnumerable<RecipeItem> items) =>
        new(menuItemId, [.. items.OrderBy(item => item.IngredientId)]);

    /// <summary>Si pide los mismos ingredientes en las mismas cantidades.</summary>
    public bool HasSameQuantities(Recipe other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Items.Select(item => (item.IngredientId, item.QuantityRequired))
            .SequenceEqual(other.Items.Select(item => (item.IngredientId, item.QuantityRequired)));
    }

    /// <summary>
    /// Consumo de cada ingrediente para una cantidad vendida: <c>cantidad × quantity_required</c>,
    /// redondeado a cuatro decimales (S-01). Se omite el ingrediente cuyo consumo redondea a 0, porque no
    /// genera movimiento (RN-05-05).
    /// </summary>
    /// <param name="units">Cantidad del producto, 0 o más.</param>
    public IReadOnlyList<IngredientConsumption> ConsumptionFor(decimal units)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(units);

        return
        [
            .. Items
                .Select(item => new IngredientConsumption(
                    item.IngredientId,
                    Quantity.From(units * item.QuantityRequired.Value)))
                .Where(consumption => consumption.Quantity != Quantity.Zero),
        ];
    }
}
