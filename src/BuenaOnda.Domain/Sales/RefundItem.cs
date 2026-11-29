using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Línea de un reintegro: cantidad de una línea de venta e importe que se devuelve por ella.
/// </summary>
public sealed class RefundItem : Entity<long>
{
    /// <summary>Mayor importe unitario que admite la persistencia.</summary>
    public const decimal MaxUnitAmount = 9_999_999_999.99m;

    // Para reconstruirla desde la persistencia.
    private RefundItem()
    {
    }

    internal RefundItem(
        long saleId,
        long saleItemId,
        decimal quantity,
        Money unitAmount,
        Money amount,
        bool restock,
        DateTimeOffset now)
    {
        SaleId = saleId;
        SaleItemId = saleItemId;
        Quantity = quantity;
        UnitAmount = unitAmount;
        Amount = amount;
        Restock = restock;
        CreatedAt = now;
    }

    public long RefundId { get; private set; }

    /// <summary>La del reintegro: la línea reintegrada debe ser de esa venta (RN-09-17).</summary>
    public long SaleId { get; private set; }

    public long SaleItemId { get; private set; }

    public decimal Quantity { get; private set; }

    public Money UnitAmount { get; private set; }

    /// <summary>Cantidad × importe unitario, con dos decimales.</summary>
    public Money Amount { get; private set; }

    /// <summary>Si devuelve stock al confirmar (RN-09-23).</summary>
    public bool Restock { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
