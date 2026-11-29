using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Descuento que se puede aplicar a una venta. No se elimina: se desactiva.
/// </summary>
public sealed class Discount : Entity<long>
{
    public const int NameMaxLength = 100;

    /// <summary>Mayor valor que admite la persistencia.</summary>
    public const decimal MaxValue = 9_999_999_999.99m;

    // Para reconstruirlo desde la persistencia.
    private Discount()
    {
    }

    public string Name { get; private set; } = null!;

    public DiscountType DiscountType { get; private set; }

    /// <summary>Porcentaje o importe, según el tipo, con dos decimales.</summary>
    public decimal Value { get; private set; }

    /// <summary>Primer día de vigencia; sin valor, no tiene comienzo.</summary>
    public DateOnly? StartDate { get; private set; }

    /// <summary>Último día de vigencia; sin valor, no vence.</summary>
    public DateOnly? EndDate { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Descuento nuevo, activo.</summary>
    /// <remarks>El nombre se recorta y el valor se redondea a dos decimales.</remarks>
    public static Result<Discount> Create(
        string name,
        DiscountType discountType,
        decimal value,
        DateOnly? startDate,
        DateOnly? endDate,
        DateTimeOffset now)
    {
        var discount = new Discount { CreatedAt = now };
        var applied = discount.Update(name, discountType, value, startDate, endDate, isActive: true, now);

        if (applied.IsFailure)
        {
            return applied.Error;
        }

        return discount;
    }

    /// <summary>
    /// Reemplaza los datos y el estado. Devuelve <c>false</c> si no cambió nada, y en ese caso conserva la
    /// fecha de modificación.
    /// </summary>
    /// <remarks>Aplica las mismas reglas que <see cref="Create"/>.</remarks>
    public Result<bool> Update(
        string name,
        DiscountType discountType,
        decimal value,
        DateOnly? startDate,
        DateOnly? endDate,
        bool isActive,
        DateTimeOffset now)
    {
        var newName = name?.Trim() ?? string.Empty;

        if (newName.Length is 0 or > NameMaxLength)
        {
            return SalesErrors.InvalidDiscountName;
        }

        var newValue = value is > 0 and <= MaxValue
            ? Math.Round(value, Money.Decimals, MidpointRounding.AwayFromZero)
            : 0m;

        // Se valida redondeado: 99,999 llega a 100 (RN-08-10).
        if (newValue == 0m || (discountType == DiscountType.Percentage && newValue >= 100m))
        {
            return SalesErrors.InvalidDiscountValue;
        }

        if (startDate > endDate)
        {
            return SalesErrors.InvalidDiscountDateRange;
        }

        if (newName == Name
            && discountType == DiscountType
            && newValue == Value
            && startDate == StartDate
            && endDate == EndDate
            && isActive == IsActive)
        {
            return false;
        }

        Name = newName;
        DiscountType = discountType;
        Value = newValue;
        StartDate = startDate;
        EndDate = endDate;
        IsActive = isActive;
        UpdatedAt = now;
        return true;
    }

    /// <summary>Si la fecha está dentro de la vigencia, con ambos extremos incluidos.</summary>
    public bool IsCurrentOn(DateOnly date) => !(date < StartDate) && !(date > EndDate);

    /// <summary>Importe sin redondear que descuenta sobre un subtotal (S-04).</summary>
    internal decimal AmountOver(Money subtotal) =>
        DiscountType == DiscountType.Percentage ? subtotal.Amount * Value / 100m : Value;
}
