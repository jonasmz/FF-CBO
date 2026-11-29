using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Venta de mesa o directa con sus líneas y descuentos. Mantiene sus totales (RN-08-08).
/// </summary>
public sealed class Sale : Entity<long>
{
    public const int NotesMaxLength = 1000;

    /// <summary>Mayor importe, de línea o de venta, que admite la persistencia.</summary>
    public const decimal MaxAmount = 999_999_999_999.99m;

    private readonly List<SaleItem> _items = [];
    private readonly List<SaleDiscount> _discounts = [];

    // Para reconstruirla desde la persistencia.
    private Sale()
    {
    }

    public SaleType SaleType { get; private set; }

    public SaleStatus Status { get; private set; }

    /// <summary>Mesa; solo la tiene una venta de mesa.</summary>
    public long? TableId { get; private set; }

    public long? EmployeeId { get; private set; }

    public UserId CreatedByUserId { get; private set; }

    /// <summary>Suma de los totales de línea.</summary>
    public Money SubtotalAmount { get; private set; }

    public Money DiscountAmount { get; private set; }

    /// <summary>Subtotal menos descuentos (RN-08-08).</summary>
    public Money TotalAmount { get; private set; }

    public string? Notes { get; private set; }

    public DateTimeOffset OpenedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public string? CancellationReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Líneas en el orden en que se cargaron, que es el de sus identificadores.</summary>
    public IReadOnlyList<SaleItem> Items => [.. _items.OrderBy(item => item.Id)];

    /// <summary>Descuentos aplicados, en el orden de sus identificadores.</summary>
    public IReadOnlyList<SaleDiscount> Discounts => [.. _discounts.OrderBy(discount => discount.Id)];

    /// <summary>
    /// Venta nueva, abierta y sin líneas. La de mesa exige una mesa activa y la directa no la admite
    /// (RN-08-01); el empleado es opcional y debe estar activo (RN-08-03).
    /// </summary>
    /// <remarks>Que la mesa no tenga otra venta abierta (RN-08-02) lo comprueba quien llama.</remarks>
    public static Result<Sale> Open(
        SaleType saleType,
        DiningTable? table,
        Employee? employee,
        string? notes,
        UserId createdByUserId,
        DateTimeOffset now)
    {
        if (saleType == SaleType.Table && table is null)
        {
            return SalesErrors.TableRequired;
        }

        if (saleType == SaleType.Direct && table is not null)
        {
            return SalesErrors.TableNotAllowed;
        }

        if (table is { IsActive: false })
        {
            return CatalogErrors.TableInactive;
        }

        if (employee is { IsActive: false })
        {
            return AdministrationErrors.EmployeeInactive;
        }

        var newNotes = Optional(notes);

        if (newNotes?.Length > NotesMaxLength)
        {
            return SalesErrors.InvalidNotes;
        }

        return new Sale
        {
            SaleType = saleType,
            Status = SaleStatus.Open,
            TableId = table?.Id,
            EmployeeId = employee?.Id,
            CreatedByUserId = createdByUserId,
            Notes = newNotes,
            OpenedAt = now,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>
    /// Reemplaza el empleado y las observaciones. Devuelve <c>false</c> si no cambió nada. Un empleado
    /// inactivo no se puede asignar, pero el que la venta ya tiene se puede conservar.
    /// </summary>
    public Result<bool> UpdateDetails(Employee? employee, string? notes, DateTimeOffset now)
    {
        if (Status != SaleStatus.Open)
        {
            return SalesErrors.NotOpen;
        }

        if (employee is { IsActive: false } && employee.Id != EmployeeId)
        {
            return AdministrationErrors.EmployeeInactive;
        }

        var newNotes = Optional(notes);

        if (newNotes?.Length > NotesMaxLength)
        {
            return SalesErrors.InvalidNotes;
        }

        if (employee?.Id == EmployeeId && newNotes == Notes)
        {
            return false;
        }

        EmployeeId = employee?.Id;
        Notes = newNotes;
        UpdatedAt = now;
        return true;
    }

    /// <summary>
    /// Agrega una línea con el nombre y el precio actuales del producto (RN-08-05), que debe estar disponible
    /// y en una categoría activa (RN-08-04). Repetir un producto crea otra línea.
    /// </summary>
    /// <param name="product">Producto.</param>
    /// <param name="category">Categoría del producto.</param>
    /// <param name="quantity">Cantidad; se redondea a tres decimales.</param>
    /// <param name="notes">Observaciones de la línea.</param>
    /// <param name="now">Fecha del cambio.</param>
    public Result<SaleItem> AddItem(
        MenuItem product,
        Category category,
        decimal quantity,
        string? notes,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(category);

        if (category.Id != product.CategoryId)
        {
            throw new ArgumentException("La categoría es de otro producto.", nameof(category));
        }

        if (Status != SaleStatus.Open)
        {
            return SalesErrors.NotOpen;
        }

        if (!product.IsOffered(category.IsActive))
        {
            return SalesErrors.ProductNotOffered;
        }

        var line = Line(quantity, product.Price, notes, otherLines: SubtotalAmount.Amount);

        if (line.IsFailure)
        {
            return line.Error;
        }

        var (newQuantity, lineTotal, newNotes) = line.Value;
        var subtotal = Money.From(SubtotalAmount.Amount + lineTotal.Amount);
        var amounts = DiscountAmounts(_discounts.Select(applied => applied.Discount), subtotal);

        if (amounts.IsFailure)
        {
            return amounts.Error;
        }

        var item = new SaleItem(
            product.Id, product.Name, newQuantity, product.Price, lineTotal, newNotes, now);

        _items.Add(item);
        SetTotals(subtotal, amounts.Value, now);
        return item;
    }

    /// <summary>
    /// Cambia la cantidad y las observaciones de una línea, que conserva su precio. Devuelve <c>false</c> si no
    /// cambió nada.
    /// </summary>
    public Result<bool> ChangeItem(long itemId, decimal quantity, string? notes, DateTimeOffset now)
    {
        var found = EditableItem(itemId);

        if (found.IsFailure)
        {
            return found.Error;
        }

        var item = found.Value;
        var line = Line(
            quantity,
            item.UnitPrice,
            notes,
            otherLines: SubtotalAmount.Amount - item.LineTotalAmount.Amount);

        if (line.IsFailure)
        {
            return line.Error;
        }

        var (newQuantity, lineTotal, newNotes) = line.Value;

        if (newQuantity == item.Quantity && newNotes == item.Notes)
        {
            return false;
        }

        var subtotal = Money.From(
            SubtotalAmount.Amount - item.LineTotalAmount.Amount + lineTotal.Amount);
        var amounts = DiscountAmounts(_discounts.Select(applied => applied.Discount), subtotal);

        if (amounts.IsFailure)
        {
            return amounts.Error;
        }

        item.Change(newQuantity, lineTotal, newNotes, now);
        SetTotals(subtotal, amounts.Value, now);
        return true;
    }

    /// <summary>
    /// Quita una línea de una venta abierta (RN-08-07). Al quitar la última, la venta pierde también sus
    /// descuentos.
    /// </summary>
    public Result RemoveItem(long itemId, DateTimeOffset now)
    {
        var found = EditableItem(itemId);

        if (found.IsFailure)
        {
            return found.Error;
        }

        var item = found.Value;
        var subtotal = Money.From(SubtotalAmount.Amount - item.LineTotalAmount.Amount);

        if (_items.Count == 1)
        {
            _items.Clear();
            _discounts.Clear();
            SetTotals(subtotal, [], now);
            return Result.Success();
        }

        var amounts = DiscountAmounts(_discounts.Select(applied => applied.Discount), subtotal);

        if (amounts.IsFailure)
        {
            return amounts.Error;
        }

        _items.Remove(item);
        SetTotals(subtotal, amounts.Value, now);
        return Result.Success();
    }

    /// <summary>
    /// Aplica a una venta abierta un descuento activo y vigente (RN-08-11), una sola vez (RN-08-12). La
    /// vigencia solo se comprueba al aplicarlo.
    /// </summary>
    /// <param name="discount">Descuento.</param>
    /// <param name="today">Fecha de hoy en el restaurante.</param>
    /// <param name="now">Fecha del cambio.</param>
    public Result<SaleDiscount> ApplyDiscount(Discount discount, DateOnly today, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(discount);

        if (Status != SaleStatus.Open)
        {
            return SalesErrors.NotOpen;
        }

        if (_discounts.Any(applied => applied.DiscountId == discount.Id))
        {
            return SalesErrors.DiscountAlreadyApplied;
        }

        if (!discount.IsActive)
        {
            return SalesErrors.DiscountInactive;
        }

        if (!discount.IsCurrentOn(today))
        {
            return SalesErrors.DiscountNotCurrent;
        }

        var amounts = DiscountAmounts(
            _discounts.Select(applied => applied.Discount).Append(discount), SubtotalAmount);

        if (amounts.IsFailure)
        {
            return amounts.Error;
        }

        var added = new SaleDiscount(discount, amounts.Value[^1], now);

        _discounts.Add(added);
        SetTotals(SubtotalAmount, amounts.Value, now);
        return added;
    }

    /// <summary>
    /// Quita un descuento de una venta abierta y recalcula los demás. Si con sus valores vigentes ya no se
    /// admitieran, conservan el importe que tenían: quitar un descuento siempre es posible.
    /// </summary>
    public Result RemoveDiscount(long discountId, DateTimeOffset now)
    {
        if (Status != SaleStatus.Open)
        {
            return SalesErrors.NotOpen;
        }

        var applied = _discounts.SingleOrDefault(candidate => candidate.DiscountId == discountId);

        if (applied is null)
        {
            return SalesErrors.DiscountNotApplied;
        }

        _discounts.Remove(applied);

        var amounts = DiscountAmounts(_discounts.Select(other => other.Discount), SubtotalAmount);

        SetTotals(
            SubtotalAmount,
            amounts.IsSuccess ? amounts.Value : [.. _discounts.Select(other => other.AppliedAmount)],
            now);
        return Result.Success();
    }

    private Result<SaleItem> EditableItem(long itemId)
    {
        if (Status != SaleStatus.Open)
        {
            return SalesErrors.NotOpen;
        }

        var item = _items.SingleOrDefault(candidate => candidate.Id == itemId);

        return item is null ? SalesErrors.ItemNotFound : item;
    }

    private static Result<(decimal Quantity, Money Total, string? Notes)> Line(
        decimal quantity,
        Money unitPrice,
        string? notes,
        decimal otherLines)
    {
        var rounded = quantity is > 0 and <= SaleItem.MaxQuantity
            ? Math.Round(quantity, SaleItem.QuantityDecimals, MidpointRounding.AwayFromZero)
            : 0m;

        if (rounded == 0m)
        {
            return Result<(decimal, Money, string?)>.Failure(SalesErrors.InvalidQuantity);
        }

        var newNotes = Optional(notes);

        if (newNotes?.Length > NotesMaxLength)
        {
            return Result<(decimal, Money, string?)>.Failure(SalesErrors.InvalidNotes);
        }

        var total = Money.From(rounded * unitPrice.Amount);

        // El subtotal incluye la línea: acotarlo acota también su total.
        if (otherLines + total.Amount > MaxAmount)
        {
            return Result<(decimal, Money, string?)>.Failure(SalesErrors.AmountOutOfRange);
        }

        return Result<(decimal, Money, string?)>.Success((rounded, total, newNotes));
    }

    /// <summary>
    /// Importe de cada descuento sobre el subtotal (RN-08-13), en el mismo orden, o el motivo por el que no
    /// se admiten. Su suma debe ser menor que el subtotal (RN-08-14).
    /// </summary>
    private static Result<IReadOnlyList<Money>> DiscountAmounts(
        IEnumerable<Discount> discounts,
        Money subtotal)
    {
        var amounts = new List<Money>();
        var sum = 0m;

        foreach (var discount in discounts)
        {
            var amount = discount.AmountOver(subtotal);

            if (amount > SaleDiscount.MaxAmount)
            {
                return Result<IReadOnlyList<Money>>.Failure(SalesErrors.AmountOutOfRange);
            }

            amounts.Add(Money.From(amount));
            sum += amounts[^1].Amount;
        }

        if (amounts.Count > 0 && sum >= subtotal.Amount)
        {
            return Result<IReadOnlyList<Money>>.Failure(SalesErrors.DiscountsExceedSubtotal);
        }

        // Un porcentaje sobre un subtotal muy bajo puede redondearse a 0.
        if (amounts.Any(amount => amount.Amount == 0m))
        {
            return Result<IReadOnlyList<Money>>.Failure(SalesErrors.DiscountWithoutAmount);
        }

        return Result<IReadOnlyList<Money>>.Success(amounts);
    }

    /// <param name="subtotal">Suma de los totales de línea.</param>
    /// <param name="amounts">Importes de los descuentos, en el orden en que están en la lista.</param>
    /// <param name="now">Fecha del cambio.</param>
    private void SetTotals(Money subtotal, IReadOnlyList<Money> amounts, DateTimeOffset now)
    {
        for (var index = 0; index < _discounts.Count; index++)
        {
            _discounts[index].Recalculate(amounts[index]);
        }

        SubtotalAmount = subtotal;
        DiscountAmount = Money.From(amounts.Sum(amount => amount.Amount));
        TotalAmount = Money.From(subtotal.Amount - DiscountAmount.Amount);
        UpdatedAt = now;
    }

    private static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
