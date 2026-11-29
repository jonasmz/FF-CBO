using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Domain.Purchasing;

/// <summary>
/// Línea de una orden de compra. Solo se crea como parte de una <see cref="PurchaseOrder"/>.
/// </summary>
public sealed class PurchaseOrderItem : Entity<long>
{
    // Para reconstruirla desde la persistencia.
    private PurchaseOrderItem()
    {
    }

    internal PurchaseOrderItem(
        long ingredientId,
        Quantity quantity,
        decimal unitPrice,
        Money lineTotalAmount,
        DateTimeOffset now)
    {
        IngredientId = ingredientId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        LineTotalAmount = lineTotalAmount;
        CreatedAt = now;
    }

    public long PurchaseOrderId { get; private set; }

    public long IngredientId { get; private set; }

    /// <summary>Cantidad en la unidad base del ingrediente, mayor que 0 (RN-06-04).</summary>
    public Quantity Quantity { get; private set; }

    /// <summary>Precio por unidad base, con cuatro decimales.</summary>
    public decimal UnitPrice { get; private set; }

    /// <summary>Cantidad × precio, con dos decimales (RN-06-05).</summary>
    public Money LineTotalAmount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
