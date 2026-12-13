namespace BuenaOnda.Domain.Catalog;

/// <summary>
/// Producto de un combo y su cantidad. Solo se crea y se modifica como parte de un <see cref="Combo"/>.
/// </summary>
public sealed class ComboItem
{
    // Para reconstruirlo desde la persistencia.
    private ComboItem()
    {
    }

    internal ComboItem(long menuItemId, decimal quantity)
    {
        MenuItemId = menuItemId;
        Quantity = quantity;
    }

    public long ComboId { get; private set; }

    public long MenuItemId { get; private set; }

    /// <summary>Mayor que 0, con tres decimales.</summary>
    public decimal Quantity { get; internal set; }
}
