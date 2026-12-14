using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Sales;

public sealed partial class Sale
{
    private readonly List<SaleCombo> _combos = [];

    /// <summary>Combos agregados, en el orden de sus identificadores.</summary>
    public IReadOnlyList<SaleCombo> Combos => [.. _combos.OrderBy(combo => combo.Id)];

    /// <summary>Líneas de un combo de la venta.</summary>
    public IReadOnlyList<SaleItem> ItemsOf(SaleCombo saleCombo) =>
        [.. _items.Where(item => item.SaleCombo == saleCombo).OrderBy(item => item.Id)];

    /// <summary>
    /// Agrega un combo que se ofrece (RN-10-05) con una línea por producto, de cantidad = la del combo × la
    /// cantidad de combos (RN-10-07), con el nombre y el precio actuales (RN-10-08), y su descuento
    /// (RN-10-09). No se combina con los descuentos de la venta (RN-10-12).
    /// </summary>
    /// <param name="combo">Combo, con sus productos.</param>
    /// <param name="products">Productos del combo.</param>
    /// <param name="categories">Categorías de esos productos.</param>
    /// <param name="quantity">Cantidad de combos, entera y mayor que 0.</param>
    /// <param name="now">Fecha del cambio.</param>
    public Result<SaleCombo> AddCombo(
        Combo combo,
        IReadOnlyCollection<MenuItem> products,
        IReadOnlyCollection<Category> categories,
        int quantity,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(combo);
        ArgumentNullException.ThrowIfNull(products);
        ArgumentNullException.ThrowIfNull(categories);

        if (Status != SaleStatus.Open)
        {
            return SalesErrors.NotOpen;
        }

        if (quantity < 1)
        {
            return SalesErrors.InvalidComboQuantity;
        }

        if (_discounts.Count > 0)
        {
            return SalesErrors.ComboWithDiscounts;
        }

        var lines = new List<(MenuItem Product, decimal Quantity, Money Total)>();
        var subtotal = SubtotalAmount.Amount;

        foreach (var comboItem in combo.Items)
        {
            var product = products.Single(candidate => candidate.Id == comboItem.MenuItemId);
            var category = categories.Single(candidate => candidate.Id == product.CategoryId);

            if (!combo.IsActive || !product.IsOffered(category.IsActive))
            {
                return SalesErrors.ComboNotOffered;
            }

            var line = Line(comboItem.Quantity * quantity, product.Price, null, otherLines: subtotal);

            if (line.IsFailure)
            {
                return line.Error;
            }

            lines.Add((product, line.Value.Quantity, line.Value.Total));
            subtotal += line.Value.Total.Amount;
        }

        var linesTotal = Money.From(lines.Sum(line => line.Total.Amount));
        var discount = SaleCombo.DiscountFor(combo.DiscountType, combo.DiscountValue, quantity, linesTotal);

        if (discount.IsFailure)
        {
            return discount.Error;
        }

        var saleCombo = new SaleCombo(
            combo.Id, combo.Name, quantity, combo.DiscountType, combo.DiscountValue, now);
        var items = lines
            .Select(line => new SaleItem(
                line.Product.Id, line.Product.Name, line.Quantity, line.Product.Price, line.Total, null, now, saleCombo))
            .ToList();
        var comboDiscount = ComboDiscount() + discount.Value.Amount;
        var changed = Recalculate(
            Money.From(subtotal),
            [
                .. Lines(),
                .. items.Select(item => new AdjustableLine(
                    item.Id,
                    item.Quantity,
                    item.LineTotalAmount,
                    new ComboShare(linesTotal, discount.Value))),
            ],
            comboDiscount);

        if (changed.IsFailure)
        {
            return changed.Error;
        }

        saleCombo.Change(quantity, discount.Value);
        _combos.Add(saleCombo);
        _items.AddRange(items);
        SetTotals(Money.From(subtotal), changed.Value.Amounts, changed.Value.Adjustments, now);
        return saleCombo;
    }

    /// <summary>
    /// Cambia la cantidad de un combo y recalcula sus líneas, que conservan su precio, y su descuento
    /// (RN-10-11). Devuelve <c>false</c> si no cambió nada.
    /// </summary>
    public Result<bool> ChangeCombo(long saleComboId, int quantity, DateTimeOffset now)
    {
        var found = EditableCombo(saleComboId);

        if (found.IsFailure)
        {
            return found.Error;
        }

        if (quantity < 1)
        {
            return SalesErrors.InvalidComboQuantity;
        }

        var saleCombo = found.Value;

        if (quantity == saleCombo.Quantity)
        {
            return false;
        }

        var items = ItemsOf(saleCombo);
        var subtotal = SubtotalAmount.Amount - items.Sum(item => item.LineTotalAmount.Amount);
        var lines = new List<(SaleItem Item, decimal Quantity, Money Total)>();

        foreach (var item in items)
        {
            // La cantidad de la línea es múltiplo exacto de la cantidad de combos.
            var line = Line(
                item.Quantity / saleCombo.Quantity * quantity, item.UnitPrice, item.Notes, otherLines: subtotal);

            if (line.IsFailure)
            {
                return line.Error;
            }

            lines.Add((item, line.Value.Quantity, line.Value.Total));
            subtotal += line.Value.Total.Amount;
        }

        var discount = SaleCombo.DiscountFor(
            saleCombo.DiscountType,
            saleCombo.DiscountValue,
            quantity,
            Money.From(lines.Sum(line => line.Total.Amount)));

        if (discount.IsFailure)
        {
            return discount.Error;
        }

        var comboDiscount = ComboDiscount() - saleCombo.DiscountAmount.Amount + discount.Value.Amount;
        var changed = Recalculate(
            Money.From(subtotal),
            [
                .. Lines().Where(other => items.All(item => item.Id != other.ItemId)),
                .. lines.Select(line => new AdjustableLine(
                    line.Item.Id,
                    line.Quantity,
                    line.Total,
                    new ComboShare(Money.From(lines.Sum(other => other.Total.Amount)), discount.Value))),
            ],
            comboDiscount);

        if (changed.IsFailure)
        {
            return changed.Error;
        }

        foreach (var (item, newQuantity, total) in lines)
        {
            item.Change(newQuantity, total, now);
        }

        saleCombo.Change(quantity, discount.Value);
        SetTotals(Money.From(subtotal), changed.Value.Amounts, changed.Value.Adjustments, now);
        return true;
    }

    /// <summary>Quita un combo con sus líneas (RN-10-11).</summary>
    public Result RemoveCombo(long saleComboId, DateTimeOffset now)
    {
        var found = EditableCombo(saleComboId);

        if (found.IsFailure)
        {
            return found.Error;
        }

        var saleCombo = found.Value;
        var items = ItemsOf(saleCombo);
        var subtotal = Money.From(SubtotalAmount.Amount - items.Sum(item => item.LineTotalAmount.Amount));
        var changed = Recalculate(
            subtotal,
            [.. Lines().Where(other => items.All(item => item.Id != other.ItemId))],
            ComboDiscount() - saleCombo.DiscountAmount.Amount);

        if (changed.IsFailure)
        {
            return changed.Error;
        }

        _items.RemoveAll(items.Contains);
        _combos.Remove(saleCombo);
        SetTotals(subtotal, changed.Value.Amounts, changed.Value.Adjustments, now);
        return Result.Success();
    }

    /// <summary>Total de las líneas de un combo y su descuento, para prorratear sus ajustes (RN-10-15).</summary>
    private ComboShare ShareOf(SaleCombo saleCombo) =>
        new(Money.From(ItemsOf(saleCombo).Sum(item => item.LineTotalAmount.Amount)), saleCombo.DiscountAmount);

    /// <summary>Suma de los descuentos de los combos.</summary>
    private decimal ComboDiscount() => _combos.Sum(saleCombo => saleCombo.DiscountAmount.Amount);

    /// <summary>
    /// Un combo de una venta abierta que se puede cambiar o quitar: sin ajustes en sus líneas (RN-10-11).
    /// </summary>
    private Result<SaleCombo> EditableCombo(long saleComboId)
    {
        if (Status != SaleStatus.Open)
        {
            return SalesErrors.NotOpen;
        }

        var saleCombo = _combos.SingleOrDefault(candidate => candidate.Id == saleComboId);

        if (saleCombo is null)
        {
            return SalesErrors.SaleComboNotFound;
        }

        var itemIds = ItemsOf(saleCombo).Select(item => item.Id).ToHashSet();

        return _adjustments.Any(adjustment => adjustment.SaleItemId is { } id && itemIds.Contains(id))
            ? SalesErrors.ItemHasAdjustments
            : saleCombo;
    }

    /// <summary>
    /// Importes de los descuentos y de los ajustes confirmados con un subtotal, unas líneas y unos descuentos
    /// de combos nuevos, o por qué el cambio no se admite.
    /// </summary>
    private Result<(IReadOnlyList<Money> Amounts, IReadOnlyList<(SaleAdjustment, Money)> Adjustments)> Recalculate(
        Money subtotal,
        IReadOnlyList<AdjustableLine> lines,
        decimal comboDiscount)
    {
        var amounts = AmountsFor(_discounts.Select(applied => applied.Discount), subtotal, comboDiscount);

        if (amounts.IsFailure)
        {
            return Result<(IReadOnlyList<Money>, IReadOnlyList<(SaleAdjustment, Money)>)>.Failure(amounts.Error);
        }

        var adjusted = AdjustmentsFor(lines, subtotal, amounts.Value, comboDiscount: comboDiscount);

        return adjusted.IsFailure
            ? Result<(IReadOnlyList<Money>, IReadOnlyList<(SaleAdjustment, Money)>)>.Failure(adjusted.Error)
            : Result<(IReadOnlyList<Money>, IReadOnlyList<(SaleAdjustment, Money)>)>.Success(
                (amounts.Value, adjusted.Value));
    }
}
