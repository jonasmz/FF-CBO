using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Descuento aplicado a una venta. Solo se crea y se modifica como parte de una <see cref="Sale"/>.
/// </summary>
public sealed class SaleDiscount : Entity<long>
{
    /// <summary>Mayor importe aplicado que admite la persistencia.</summary>
    public const decimal MaxAmount = 9_999_999_999.99m;

    // Para reconstruirlo desde la persistencia.
    private SaleDiscount()
    {
    }

    internal SaleDiscount(Discount discount, Money appliedAmount, DateTimeOffset now)
    {
        Discount = discount;
        DiscountId = discount.Id;
        AppliedAmount = appliedAmount;
        CreatedAt = now;
    }

    public long SaleId { get; private set; }

    public long DiscountId { get; private set; }

    /// <summary>Definición vigente, con la que se recalcula el importe.</summary>
    public Discount Discount { get; private set; } = null!;

    /// <summary>Importe descontado, mayor que 0.</summary>
    public Money AppliedAmount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    internal void Recalculate(Money appliedAmount) => AppliedAmount = appliedAmount;
}
