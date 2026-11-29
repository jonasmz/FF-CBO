using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Inventory;

/// <summary>
/// Insumo con su unidad base, costo y saldo de stock. No se elimina: se desactiva.
/// </summary>
public sealed class Ingredient : Entity<long>
{
    public const int NameMaxLength = 120;
    public const int BaseUnitMaxLength = 20;
    public const int UnitPriceDecimals = 4;

    /// <summary>Mayor costo unitario que admite la persistencia.</summary>
    public const decimal MaxUnitPrice = 9_999_999_999.9999m;

    // Para reconstruirlo desde la persistencia.
    private Ingredient()
    {
    }

    /// <summary>Nombre único sin distinguir mayúsculas, sin espacios sobrantes (RN-05-01).</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Unidad en que se expresan el costo, el stock y las recetas (RN-05-02).</summary>
    public string BaseUnit { get; private set; } = null!;

    /// <summary>Costo por unidad base, con cuatro decimales.</summary>
    public decimal UnitPrice { get; private set; }

    /// <summary>Saldo. Solo cambia mediante movimientos de stock (RN-05-03).</summary>
    public Quantity StockQuantity { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Ingrediente nuevo, activo y sin stock.</summary>
    /// <remarks>Los textos se recortan y el costo se redondea a cuatro decimales.</remarks>
    public static Result<Ingredient> Create(string name, string baseUnit, decimal unitPrice, DateTimeOffset now)
    {
        var ingredient = new Ingredient { CreatedAt = now };
        var applied = ingredient.Update(name, baseUnit, unitPrice, isActive: true, isBaseUnitInUse: false, now);

        if (applied.IsFailure)
        {
            return applied.Error;
        }

        return ingredient;
    }

    /// <summary>
    /// Reemplaza los datos y el estado, sin tocar el saldo. Devuelve <c>false</c> si no cambió nada, y en
    /// ese caso conserva la fecha de modificación.
    /// </summary>
    /// <remarks>
    /// Los textos se recortan y el costo se redondea a cuatro decimales. La unidad base no cambia si ya hay
    /// cantidades expresadas en ella: movimientos registrados, recetas (RN-05-02) u órdenes de compra en
    /// borrador o pedidas (RN-06-11).
    /// </remarks>
    public Result<bool> Update(
        string name,
        string baseUnit,
        decimal unitPrice,
        bool isActive,
        bool isBaseUnitInUse,
        DateTimeOffset now)
    {
        var newName = name?.Trim() ?? string.Empty;
        var newBaseUnit = baseUnit?.Trim() ?? string.Empty;

        if (newName.Length is 0 or > NameMaxLength)
        {
            return InventoryErrors.InvalidIngredientName;
        }

        if (newBaseUnit.Length is 0 or > BaseUnitMaxLength)
        {
            return InventoryErrors.InvalidBaseUnit;
        }

        if (unitPrice is < 0 or > MaxUnitPrice)
        {
            return InventoryErrors.InvalidUnitPrice;
        }

        if (isBaseUnitInUse && newBaseUnit != BaseUnit)
        {
            return InventoryErrors.BaseUnitLocked;
        }

        var newUnitPrice = Math.Round(unitPrice, UnitPriceDecimals, MidpointRounding.AwayFromZero);

        if (newName == Name && newBaseUnit == BaseUnit && newUnitPrice == UnitPrice && isActive == IsActive)
        {
            return false;
        }

        Name = newName;
        BaseUnit = newBaseUnit;
        UnitPrice = newUnitPrice;
        IsActive = isActive;
        UpdatedAt = now;
        return true;
    }

    /// <summary>
    /// Toma como costo el precio de la compra recibida (RN-06-09, S-03). Solo lo usa la recepción de órdenes.
    /// </summary>
    internal void ApplyPurchasePrice(decimal unitPrice, DateTimeOffset now)
    {
        UnitPrice = unitPrice;
        UpdatedAt = now;
    }

    /// <summary>
    /// Suma al saldo la cantidad de un movimiento, que puede dejarlo negativo (RN-05-04). Solo lo usa el
    /// registro de movimientos: el saldo no cambia de otra forma (RN-05-03).
    /// </summary>
    public Result<Quantity> Apply(StockMovement movement)
    {
        ArgumentNullException.ThrowIfNull(movement);

        if (movement.IngredientId != Id)
        {
            throw new ArgumentException("El movimiento es de otro ingrediente.", nameof(movement));
        }

        var balance = StockQuantity.Value + movement.QuantityDelta.Value;

        if (Math.Abs(balance) > StockMovement.MaxQuantity)
        {
            return InventoryErrors.StockOutOfRange;
        }

        StockQuantity = Quantity.From(balance);
        UpdatedAt = movement.OccurredAt;
        return StockQuantity;
    }
}
