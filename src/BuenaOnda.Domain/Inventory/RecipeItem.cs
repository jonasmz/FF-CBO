using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Inventory;

/// <summary>
/// Cantidad de un ingrediente que consume una unidad de un producto. Solo se crea como parte de una
/// <see cref="Recipe"/>.
/// </summary>
public sealed class RecipeItem : Entity<long>
{
    // Para reconstruirlo desde la persistencia.
    private RecipeItem()
    {
    }

    internal RecipeItem(long menuItemId, long ingredientId, Quantity quantityRequired, DateTimeOffset now)
    {
        MenuItemId = menuItemId;
        IngredientId = ingredientId;
        QuantityRequired = quantityRequired;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public long MenuItemId { get; private set; }

    public long IngredientId { get; private set; }

    /// <summary>Cantidad en la unidad base del ingrediente, mayor que 0 (RN-05-09).</summary>
    public Quantity QuantityRequired { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
}
