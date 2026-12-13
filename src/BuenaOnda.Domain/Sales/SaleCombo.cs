using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Combo agregado a una venta, con su descuento copiado del momento (RN-10-08). Sus productos son líneas de
/// la venta que lo referencian. Solo se crea y se modifica como parte de una <see cref="Sale"/>.
/// </summary>
public sealed class SaleCombo : Entity<long>
{
    /// <summary>Mayor importe de descuento que admite la persistencia.</summary>
    public const decimal MaxDiscountAmount = 9_999_999_999.99m;

    // Para reconstruirlo desde la persistencia.
    private SaleCombo()
    {
    }

    internal SaleCombo(
        long comboId,
        string comboName,
        int quantity,
        DiscountType discountType,
        decimal discountValue,
        DateTimeOffset now)
    {
        ComboId = comboId;
        ComboName = comboName;
        Quantity = quantity;
        DiscountType = discountType;
        DiscountValue = discountValue;
        CreatedAt = now;
    }

    public long SaleId { get; private set; }

    public long ComboId { get; private set; }

    /// <summary>Nombre del combo al agregarlo (RN-10-08).</summary>
    public string ComboName { get; private set; } = null!;

    /// <summary>Cantidad de combos, entera y mayor que 0 (RN-10-07).</summary>
    public int Quantity { get; private set; }

    public DiscountType DiscountType { get; private set; }

    /// <summary>Porcentaje o importe por combo, copiado al agregarlo (RN-10-08).</summary>
    public decimal DiscountValue { get; private set; }

    /// <summary>Descuento sobre el total de sus líneas (RN-10-09).</summary>
    public Money DiscountAmount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Descuento de un combo sobre el total de sus líneas (RN-10-09): un porcentaje, redondeado, o el importe
    /// fijo por la cantidad de combos. Debe ser menor que ese total.
    /// </summary>
    public static Result<Money> DiscountFor(
        DiscountType discountType,
        decimal discountValue,
        int quantity,
        Money linesTotal)
    {
        var amount = discountType == DiscountType.Percentage
            ? Money.From(linesTotal.Amount * discountValue / 100m)
            : Money.From(discountValue * quantity);

        if (amount.Amount >= linesTotal.Amount)
        {
            return Result<Money>.Failure(SalesErrors.ComboDiscountExceeds);
        }

        return amount.Amount > MaxDiscountAmount
            ? Result<Money>.Failure(SalesErrors.AmountOutOfRange)
            : Result<Money>.Success(amount);
    }

    internal void Change(int quantity, Money discountAmount)
    {
        Quantity = quantity;
        DiscountAmount = discountAmount;
    }
}
