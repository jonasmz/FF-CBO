using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Domain.Catalog;

/// <summary>Producto y cantidad con que se arma un combo.</summary>
public sealed record ComboLine(MenuItem MenuItem, decimal Quantity);

/// <summary>Precio de un combo con los precios de lista del momento.</summary>
/// <param name="ListPrice">Suma de precio × cantidad de sus productos.</param>
/// <param name="DiscountAmount">Descuento del combo sobre el precio de lista.</param>
/// <param name="FinalPrice">Precio de lista menos el descuento.</param>
public sealed record ComboPrice(Money ListPrice, Money DiscountAmount, Money FinalPrice);

/// <summary>
/// Productos que se venden juntos con un descuento propio (RN-10-01). No se elimina: se desactiva (RN-10-06).
/// </summary>
public sealed class Combo : Entity<long>
{
    public const int NameMaxLength = 120;
    public const int DescriptionMaxLength = 500;
    public const int QuantityDecimals = 3;

    /// <summary>Mayor cantidad que admite la persistencia.</summary>
    public const decimal MaxQuantity = 999_999_999.999m;

    /// <summary>Mayor valor de descuento que admite la persistencia.</summary>
    public const decimal MaxDiscountValue = 9_999_999_999.99m;

    /// <summary>Unidades mínimas, sumando las cantidades (RN-10-02).</summary>
    public const decimal MinUnits = 2m;

    private readonly List<ComboItem> _items = [];

    // Para reconstruirlo desde la persistencia.
    private Combo()
    {
    }

    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public DiscountType DiscountType { get; private set; }

    /// <summary>Porcentaje o importe, según el tipo, con dos decimales.</summary>
    public decimal DiscountValue { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>Cuándo se cargó la imagen propia; sin valor si no tiene.</summary>
    public DateTimeOffset? ImageUpdatedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Productos sin repetir, en orden de identificador.</summary>
    public IReadOnlyList<ComboItem> Items => [.. _items.OrderBy(item => item.MenuItemId)];

    /// <summary>Combo nuevo, activo.</summary>
    /// <remarks>Aplica las mismas reglas que <see cref="Update"/>.</remarks>
    public static Result<Combo> Create(
        string name,
        string? description,
        DiscountType discountType,
        decimal discountValue,
        IReadOnlyCollection<ComboLine> lines,
        DateTimeOffset now)
    {
        var combo = new Combo { CreatedAt = now };
        var applied = combo.Update(name, description, discountType, discountValue, lines, isActive: true, now);

        if (applied.IsFailure)
        {
            return applied.Error;
        }

        return combo;
    }

    /// <summary>
    /// Reemplaza datos, productos y estado. Devuelve <c>false</c> si no cambió nada, y en ese caso conserva
    /// la fecha de modificación.
    /// </summary>
    /// <remarks>
    /// Los textos se recortan y la descripción vacía queda sin valor. Las cantidades se redondean a tres
    /// decimales y el descuento a dos. Se aceptan productos que no se ofrecen (RN-10-05).
    /// </remarks>
    public Result<bool> Update(
        string name,
        string? description,
        DiscountType discountType,
        decimal discountValue,
        IReadOnlyCollection<ComboLine> lines,
        bool isActive,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var newName = name?.Trim() ?? string.Empty;
        var newDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        if (newName.Length is 0 or > NameMaxLength)
        {
            return CatalogErrors.InvalidComboName;
        }

        if (newDescription?.Length > DescriptionMaxLength)
        {
            return CatalogErrors.InvalidComboDescription;
        }

        var newValue = discountValue is > 0 and <= MaxDiscountValue
            ? Math.Round(discountValue, Money.Decimals, MidpointRounding.AwayFromZero)
            : 0m;

        // Se valida redondeado, como los descuentos de la venta (RN-08-10).
        if (newValue == 0m || (discountType == DiscountType.Percentage && newValue >= 100m))
        {
            return CatalogErrors.InvalidComboDiscountValue;
        }

        var quantities = new SortedDictionary<long, decimal>();
        var prices = new Dictionary<long, Money>();

        foreach (var (menuItem, quantity) in lines)
        {
            var rounded = quantity is > 0 and <= MaxQuantity
                ? Math.Round(quantity, QuantityDecimals, MidpointRounding.AwayFromZero)
                : 0m;

            if (rounded == 0m)
            {
                return CatalogErrors.InvalidComboQuantity;
            }

            if (!quantities.TryAdd(menuItem.Id, rounded))
            {
                return CatalogErrors.ComboDuplicateItem;
            }

            prices[menuItem.Id] = menuItem.Price;
        }

        if (quantities.Values.Sum() < MinUnits)
        {
            return CatalogErrors.ComboTooFewItems;
        }

        var listPrice = ListPrice(quantities, prices);

        if (discountType == DiscountType.FixedAmount && newValue >= listPrice.Amount)
        {
            return CatalogErrors.ComboDiscountExceedsPrice;
        }

        if (newName == Name
            && newDescription == Description
            && discountType == DiscountType
            && newValue == DiscountValue
            && isActive == IsActive
            && Items.Select(item => (item.MenuItemId, item.Quantity)).SequenceEqual(
                quantities.Select(pair => (pair.Key, pair.Value))))
        {
            return false;
        }

        Name = newName;
        Description = newDescription;
        DiscountType = discountType;
        DiscountValue = newValue;
        IsActive = isActive;
        ReplaceItems(quantities);
        UpdatedAt = now;
        return true;
    }

    /// <summary>Registra que se cargó (o reemplazó) la imagen del combo.</summary>
    public void SetImage(DateTimeOffset now)
    {
        ImageUpdatedAt = now;
        UpdatedAt = now;
    }

    /// <summary>Registra que se quitó la imagen. Devuelve <c>false</c> si no tenía.</summary>
    public bool ClearImage(DateTimeOffset now)
    {
        if (ImageUpdatedAt is null)
        {
            return false;
        }

        ImageUpdatedAt = null;
        UpdatedAt = now;
        return true;
    }

    /// <summary>Precio de lista, descuento y precio final con los precios dados.</summary>
    /// <param name="unitPrices">Precio de lista de cada producto del combo.</param>
    public ComboPrice PriceWith(IReadOnlyDictionary<long, Money> unitPrices)
    {
        ArgumentNullException.ThrowIfNull(unitPrices);

        var listPrice = ListPrice(
            _items.ToDictionary(item => item.MenuItemId, item => item.Quantity), unitPrices);
        var discount = DiscountType == DiscountType.Percentage
            ? Money.From(listPrice.Amount * DiscountValue / 100m)
            : Money.From(DiscountValue);

        return new ComboPrice(listPrice, discount, Money.From(listPrice.Amount - discount.Amount));
    }

    // Cada producto se redondea como una línea de venta: precio × cantidad.
    private static Money ListPrice(
        IEnumerable<KeyValuePair<long, decimal>> quantities,
        IReadOnlyDictionary<long, Money> unitPrices) =>
        Money.From(quantities.Sum(pair => Money.From(unitPrices[pair.Key].Amount * pair.Value).Amount));

    // Conserva las filas de los productos que siguen: la clave es (combo, producto).
    private void ReplaceItems(SortedDictionary<long, decimal> quantities)
    {
        _items.RemoveAll(item => !quantities.ContainsKey(item.MenuItemId));

        foreach (var (menuItemId, quantity) in quantities)
        {
            var existing = _items.Find(item => item.MenuItemId == menuItemId);

            if (existing is null)
            {
                _items.Add(new ComboItem(menuItemId, quantity));
            }
            else
            {
                existing.Quantity = quantity;
            }
        }
    }
}
