using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Línea de una venta. Solo se crea y se modifica como parte de una <see cref="Sale"/>.
/// </summary>
public sealed class SaleItem : Entity<long>
{
    public const int QuantityDecimals = 3;

    /// <summary>Mayor cantidad que admite la persistencia.</summary>
    public const decimal MaxQuantity = 999_999_999.999m;

    // Para reconstruirla desde la persistencia.
    private SaleItem()
    {
    }

    internal SaleItem(
        long menuItemId,
        string itemName,
        decimal quantity,
        Money unitPrice,
        Money lineTotalAmount,
        string? notes,
        DateTimeOffset now,
        SaleCombo? saleCombo = null)
    {
        SaleCombo = saleCombo;
        MenuItemId = menuItemId;
        ItemName = itemName;
        Quantity = quantity;
        UnitPrice = unitPrice;
        LineTotalAmount = lineTotalAmount;
        Notes = notes;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public long SaleId { get; private set; }

    /// <summary>Combo de la venta al que pertenece; nulo si la línea es suelta.</summary>
    public long? SaleComboId { get; private set; }

    public SaleCombo? SaleCombo { get; private set; }

    public long MenuItemId { get; private set; }

    /// <summary>Nombre del producto al agregarlo (RN-08-05).</summary>
    public string ItemName { get; private set; } = null!;

    /// <summary>Mayor que 0, con tres decimales (RN-08-06).</summary>
    public decimal Quantity { get; private set; }

    /// <summary>Precio del producto al agregarlo (RN-08-05).</summary>
    public Money UnitPrice { get; private set; }

    /// <summary>Cantidad × precio, con dos decimales (RN-08-06).</summary>
    public Money LineTotalAmount { get; private set; }

    public string? Notes { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    internal void Change(decimal quantity, Money lineTotalAmount, DateTimeOffset now) =>
        Change(quantity, lineTotalAmount, Notes, now);

    internal void Change(decimal quantity, Money lineTotalAmount, string? notes, DateTimeOffset now)
    {
        Quantity = quantity;
        LineTotalAmount = lineTotalAmount;
        Notes = notes;
        UpdatedAt = now;
    }
}
