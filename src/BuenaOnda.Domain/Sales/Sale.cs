using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Venta de mesa o directa con sus líneas, descuentos, cobros, ajustes y reintegros. Mantiene sus totales
/// (RN-08-08).
/// </summary>
public sealed partial class Sale : Entity<long>
{
    public const int NotesMaxLength = 1000;

    public const int CancellationReasonMaxLength = 500;

    /// <summary>Mayor importe, de línea o de venta, que admite la persistencia.</summary>
    public const decimal MaxAmount = 999_999_999_999.99m;

    private readonly List<SaleItem> _items = [];
    private readonly List<SaleDiscount> _discounts = [];
    private readonly List<Payment> _payments = [];
    private readonly List<SaleAdjustment> _adjustments = [];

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

    /// <summary>Cobros, en el orden de sus identificadores.</summary>
    public IReadOnlyList<Payment> Payments => [.. _payments.OrderBy(payment => payment.Id)];

    /// <summary>Anulaciones y cortesías, en el orden de sus identificadores.</summary>
    public IReadOnlyList<SaleAdjustment> Adjustments =>
        [.. _adjustments.OrderBy(adjustment => adjustment.Id)];

    /// <summary>Suma de los cobros.</summary>
    public Money PaidAmount => Money.From(_payments.Sum(payment => payment.Amount.Amount));

    /// <summary>Suma de los ajustes confirmados.</summary>
    public Money AdjustedAmount => Money.From(
        _adjustments.Where(adjustment => adjustment.Status == AdjustmentStatus.Confirmed)
            .Sum(adjustment => adjustment.Amount.Amount));

    /// <summary>Lo que falta cobrar: total menos ajustes confirmados y cobrado.</summary>
    public Money BalanceAmount =>
        Money.From(TotalAmount.Amount - AdjustedAmount.Amount - PaidAmount.Amount);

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
        var amounts = AmountsFor(_discounts.Select(applied => applied.Discount), subtotal);

        if (amounts.IsFailure)
        {
            return amounts.Error;
        }

        var item = new SaleItem(
            product.Id, product.Name, newQuantity, product.Price, lineTotal, newNotes, now);
        var adjusted = AdjustmentsFor(
            [.. Lines(), new AdjustableLine(item.Id, newQuantity, lineTotal)], subtotal, amounts.Value);

        if (adjusted.IsFailure)
        {
            return adjusted.Error;
        }

        _items.Add(item);
        SetTotals(subtotal, amounts.Value, adjusted.Value, now);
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
        var amounts = AmountsFor(_discounts.Select(applied => applied.Discount), subtotal);

        if (amounts.IsFailure)
        {
            return amounts.Error;
        }

        var adjusted = AdjustmentsFor(
            [
                .. Lines().Where(other => other.ItemId != item.Id),
                new AdjustableLine(item.Id, newQuantity, lineTotal),
            ],
            subtotal,
            amounts.Value);

        if (adjusted.IsFailure)
        {
            return adjusted.Error;
        }

        item.Change(newQuantity, lineTotal, newNotes, now);
        SetTotals(subtotal, amounts.Value, adjusted.Value, now);
        return true;
    }

    /// <summary>
    /// Quita una línea de una venta abierta (RN-08-07). Al quitar la última, la venta pierde también sus
    /// descuentos. Una línea con ajustes, en cualquier estado, se conserva: son parte de la historia.
    /// </summary>
    public Result RemoveItem(long itemId, DateTimeOffset now)
    {
        var found = EditableItem(itemId);

        if (found.IsFailure)
        {
            return found.Error;
        }

        var item = found.Value;

        if (_adjustments.Any(adjustment => adjustment.SaleItemId == item.Id))
        {
            return SalesErrors.ItemHasAdjustments;
        }

        var subtotal = Money.From(SubtotalAmount.Amount - item.LineTotalAmount.Amount);

        if (_items.Count == 1)
        {
            if (PaidAmount.Amount > 0m)
            {
                return SalesErrors.BelowPaid;
            }

            var remaining = AdjustmentsFor([], subtotal, []);

            if (remaining.IsFailure)
            {
                return remaining.Error;
            }

            _items.Clear();
            _discounts.Clear();
            SetTotals(subtotal, [], remaining.Value, now);
            return Result.Success();
        }

        var amounts = AmountsFor(_discounts.Select(applied => applied.Discount), subtotal);

        if (amounts.IsFailure)
        {
            return amounts.Error;
        }

        var adjusted = AdjustmentsFor(
            [.. Lines().Where(other => other.ItemId != item.Id)], subtotal, amounts.Value);

        if (adjusted.IsFailure)
        {
            return adjusted.Error;
        }

        _items.Remove(item);
        SetTotals(subtotal, amounts.Value, adjusted.Value, now);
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

        if (_combos.Count > 0)
        {
            return SalesErrors.ComboWithDiscounts;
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

        var amounts = AmountsFor(
            _discounts.Select(applied => applied.Discount).Append(discount), SubtotalAmount);

        if (amounts.IsFailure)
        {
            return amounts.Error;
        }

        var adjusted = AdjustmentsFor(Lines(), SubtotalAmount, amounts.Value, discountsChanged: true);

        if (adjusted.IsFailure)
        {
            return adjusted.Error;
        }

        var added = new SaleDiscount(discount, amounts.Value[^1], now);

        _discounts.Add(added);
        SetTotals(SubtotalAmount, amounts.Value, adjusted.Value, now);
        return added;
    }

    /// <summary>
    /// Quita un descuento de una venta abierta y recalcula los demás, y los ajustes. Si con sus valores vigentes ya no se
    /// admitieran, o el total quedara por debajo de lo cobrado, conservan el importe que tenían: quitar un
    /// descuento siempre es posible.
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

        var amounts = AmountsFor(_discounts.Select(other => other.Discount), SubtotalAmount);

        IReadOnlyList<Money> kept =
            amounts.IsSuccess ? amounts.Value : [.. _discounts.Select(other => other.AppliedAmount)];
        var adjusted = AdjustmentsFor(Lines(), SubtotalAmount, kept, discountsChanged: true);

        // Si el redondeo impidiera recalcular los ajustes, conservan su importe: el total solo sube.
        SetTotals(SubtotalAmount, kept, adjusted.IsSuccess ? adjusted.Value : [], now);
        return Result.Success();
    }

    /// <summary>
    /// Registra un cobro en una venta abierta o completada, hasta el saldo pendiente (RN-08-16). Exige la caja
    /// abierta y un medio activo (RN-08-15).
    /// </summary>
    /// <remarks>El importe se redondea a dos decimales y la referencia se recorta.</remarks>
    /// <param name="method">Medio de pago.</param>
    /// <param name="session">Sesión de caja abierta.</param>
    /// <param name="flow">Totales vigentes de la sesión, leídos con ella bloqueada.</param>
    /// <param name="amount">Importe aplicado a la venta, mayor que 0.</param>
    /// <param name="reference">Dato externo del cobro.</param>
    /// <param name="userId">Usuario que registra.</param>
    /// <param name="now">Fecha del cobro.</param>
    public Result<Payment> RecordPayment(
        PaymentMethod method,
        CashRegisterSession session,
        CashFlow flow,
        decimal amount,
        string? reference,
        UserId userId,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(session);

        if (Status == SaleStatus.Cancelled)
        {
            return SalesErrors.NotPayable;
        }

        if (session.Status != CashSessionStatus.Open)
        {
            return CashErrors.SessionClosed;
        }

        if (!method.IsActive)
        {
            return CashErrors.PaymentMethodInactive;
        }

        var rounded = amount is > 0 and <= MaxAmount ? Money.From(amount) : Money.From(0m);

        if (rounded.Amount == 0m)
        {
            return SalesErrors.InvalidPaymentAmount;
        }

        var newReference = Optional(reference);

        if (newReference?.Length > Payment.ReferenceMaxLength)
        {
            return SalesErrors.InvalidReference;
        }

        if (rounded.Amount > BalanceAmount.Amount)
        {
            return SalesErrors.PaymentExceedsBalance;
        }

        // La caja no podría cerrarse con un esperado que la persistencia no admite.
        if (method.AffectsCashBalance
            && session.ExpectedCash(flow).Amount + rounded.Amount > CashRegisterSession.MaxAmount)
        {
            return CashErrors.ExpectedCashOutOfRange;
        }

        var payment = new Payment(method.Id, session.Id, rounded, newReference, userId, now);

        _payments.Add(payment);
        RefreshPendingAdjustments();
        UpdatedAt = now;
        return payment;
    }

    /// <summary>
    /// Completa una venta abierta, una sola vez (RN-08-23), y devuelve sus asientos de caja, el de la venta y
    /// uno por ajuste confirmado, y los consumos de stock, sin lo anulado con reposición. Exige la caja abierta, al menos una línea y total mayor que 0 (RN-08-21); no exige cobros
    /// (RN-08-22) ni stock suficiente.
    /// </summary>
    /// <param name="session">Sesión de caja abierta.</param>
    /// <param name="recipes">Receta vigente de cada producto vendido; vacía si no tiene.</param>
    /// <param name="ingredients">Ingredientes de esas recetas.</param>
    /// <param name="userId">Usuario que completa.</param>
    /// <param name="employeeId">Empleado vinculado con ese usuario, si tiene.</param>
    /// <param name="now">Fecha en que se completa.</param>
    public Result<SaleCompletion> Complete(
        CashRegisterSession session,
        IReadOnlyCollection<Recipe> recipes,
        IReadOnlyCollection<Ingredient> ingredients,
        UserId userId,
        long? employeeId,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(recipes);
        ArgumentNullException.ThrowIfNull(ingredients);

        if (Status == SaleStatus.Completed)
        {
            return SalesErrors.AlreadyCompleted;
        }

        if (Status != SaleStatus.Open)
        {
            return SalesErrors.NotOpen;
        }

        if (session.Status != CashSessionStatus.Open)
        {
            return CashErrors.SessionClosed;
        }

        if (_items.Count == 0)
        {
            return SalesErrors.WithoutItems;
        }

        if (TotalAmount.Amount <= 0m)
        {
            return SalesErrors.TotalNotPositive;
        }

        var completion = SaleCompletion.For(this, session, recipes, ingredients, userId, employeeId, now);

        if (completion.IsFailure)
        {
            return completion;
        }

        Status = SaleStatus.Completed;
        CompletedAt = now;
        UpdatedAt = now;
        return completion;
    }

    /// <summary>
    /// Cancela una venta abierta sin cobros (RN-08-24, RN-08-26). No genera asientos ni consume stock
    /// (RN-08-25), cancela los ajustes pendientes y conserva sus líneas, descuentos y totales.
    /// </summary>
    /// <param name="reason">Motivo, obligatorio; se recorta.</param>
    /// <param name="now">Fecha de la cancelación.</param>
    public Result Cancel(string reason, DateTimeOffset now)
    {
        if (Status == SaleStatus.Completed)
        {
            return SalesErrors.AlreadyCompleted;
        }

        if (Status != SaleStatus.Open)
        {
            return SalesErrors.NotOpen;
        }

        var newReason = reason?.Trim() ?? string.Empty;

        if (newReason.Length is 0 or > CancellationReasonMaxLength)
        {
            return SalesErrors.InvalidCancellationReason;
        }

        if (_payments.Count > 0)
        {
            return SalesErrors.HasPayments;
        }

        foreach (var adjustment in _adjustments.Where(a => a.Status == AdjustmentStatus.Pending))
        {
            adjustment.CancelWithSale(now);
        }

        Status = SaleStatus.Cancelled;
        CancelledAt = now;
        CancellationReason = newReason;
        UpdatedAt = now;
        return Result.Success();
    }

    /// <summary>
    /// Solicita una anulación o una cortesía, que queda pendiente, en una venta abierta o completada
    /// (RN-09-12). La cortesía sin línea es de la venta y vale su saldo pendiente.
    /// </summary>
    /// <remarks>La cantidad se redondea a tres decimales y el motivo se recorta.</remarks>
    /// <param name="adjustmentType">Anulación o cortesía.</param>
    /// <param name="saleItemId">Línea ajustada; obligatoria en una anulación (RN-09-07).</param>
    /// <param name="quantity">Cantidad de la línea; se indica junto con ella.</param>
    /// <param name="restock">Si la anulación repone stock; una cortesía nunca (RN-09-08).</param>
    /// <param name="reason">Motivo, obligatorio (RN-09-04).</param>
    /// <param name="userId">Usuario que solicita.</param>
    /// <param name="now">Fecha de la solicitud.</param>
    public Result<SaleAdjustment> RequestAdjustment(
        AdjustmentType adjustmentType,
        long? saleItemId,
        decimal? quantity,
        bool restock,
        string reason,
        UserId userId,
        DateTimeOffset now)
    {
        if (Status == SaleStatus.Cancelled)
        {
            return AdjustmentErrors.SaleCancelled;
        }

        var newReason = reason?.Trim() ?? string.Empty;

        if (newReason.Length is 0 or > SaleAdjustment.ReasonMaxLength)
        {
            return AdjustmentErrors.InvalidReason;
        }

        if (adjustmentType == AdjustmentType.ProductVoid && (saleItemId is null || quantity is null))
        {
            return AdjustmentErrors.LineRequired;
        }

        if (saleItemId is null != quantity is null)
        {
            return AdjustmentErrors.IncompleteLine;
        }

        if (adjustmentType == AdjustmentType.Courtesy && restock)
        {
            return AdjustmentErrors.CourtesyWithRestock;
        }

        decimal? newQuantity = null;

        if (saleItemId is { } itemId)
        {
            if (_items.All(candidate => candidate.Id != itemId))
            {
                return SalesErrors.ItemNotFound;
            }

            newQuantity = quantity is > 0 and <= SaleItem.MaxQuantity
                ? Math.Round(quantity.Value, SaleItem.QuantityDecimals, MidpointRounding.AwayFromZero)
                : 0m;

            if (newQuantity == 0m)
            {
                return SalesErrors.InvalidQuantity;
            }
        }

        var amount = AmountToAdjust(saleItemId, newQuantity);

        if (amount.IsFailure)
        {
            return amount.Error;
        }

        var adjustment = new SaleAdjustment(
            Id, adjustmentType, saleItemId, newQuantity, amount.Value, restock, newReason, userId, now);

        _adjustments.Add(adjustment);
        return adjustment;
    }

    /// <summary>Cancela una solicitud pendiente: ADMIN o quien la creó (RN-09-03).</summary>
    public Result<SaleAdjustment> CancelAdjustment(
        long adjustmentId,
        UserId userId,
        Role role,
        DateTimeOffset now)
    {
        var adjustment = _adjustments.SingleOrDefault(candidate => candidate.Id == adjustmentId);

        if (adjustment is null)
        {
            return AdjustmentErrors.NotFound;
        }

        var cancelled = adjustment.Cancel(userId, role, now);

        return cancelled.IsSuccess ? adjustment : cancelled.Error;
    }

    /// <summary>
    /// Confirma una solicitud pendiente, recalculando su importe y comprobando de nuevo sus límites
    /// (RN-09-05). En una venta completada exige la caja abierta (RN-09-06) y devuelve el asiento negativo y,
    /// si la anulación repone stock, sus retornos; en una abierta, ambos efectos quedan para cuando se
    /// complete.
    /// </summary>
    /// <param name="adjustmentId">Ajuste.</param>
    /// <param name="session">Sesión de caja abierta; solo se usa en una venta completada.</param>
    /// <param name="lineMovements">
    /// Consumos de la línea y sus retornos anteriores; solo se usan al reponer stock de una venta completada.
    /// </param>
    /// <param name="userId">Usuario que confirma.</param>
    /// <param name="employeeId">Empleado vinculado con ese usuario, si tiene.</param>
    /// <param name="now">Fecha de la confirmación.</param>
    public Result<AdjustmentConfirmation> ConfirmAdjustment(
        long adjustmentId,
        CashRegisterSession? session,
        IReadOnlyCollection<StockMovement> lineMovements,
        UserId userId,
        long? employeeId,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lineMovements);

        var adjustment = _adjustments.SingleOrDefault(candidate => candidate.Id == adjustmentId);

        if (adjustment is null)
        {
            return AdjustmentErrors.NotFound;
        }

        if (adjustment.Status != AdjustmentStatus.Pending)
        {
            return AdjustmentErrors.NotPending;
        }

        if (Status == SaleStatus.Cancelled)
        {
            return AdjustmentErrors.SaleCancelled;
        }

        if (Status == SaleStatus.Completed)
        {
            if (session is null)
            {
                return CashErrors.SessionRequired;
            }

            if (session.Status != CashSessionStatus.Open)
            {
                return CashErrors.SessionClosed;
            }
        }

        var amount = AmountToAdjust(adjustment.SaleItemId, adjustment.Quantity);

        if (amount.IsFailure)
        {
            return amount.Error;
        }

        CashEntry? entry = null;
        IReadOnlyList<StockMovement> returns = [];

        adjustment.Confirm(amount.Value, userId, now);

        if (Status == SaleStatus.Completed)
        {
            entry = CashEntry.ForAdjustment(session!.Id, adjustment, userId, now);

            if (adjustment.Restock)
            {
                returns =
                [
                    .. StockReturn
                        .For(lineMovements, ConsumedUnits(adjustment.SaleItemId!.Value), adjustment.Quantity!.Value)
                        .Select(returned => StockMovement.AdjustmentReturn(
                            adjustment, returned, userId, employeeId, now)),
                ];
            }
        }

        RefreshPendingAdjustments();
        UpdatedAt = now;
        return new AdjustmentConfirmation(adjustment, entry, returns);
    }

    /// <summary>
    /// Cantidad de una línea que no se repone por anulaciones confirmadas antes de completar la venta: es la
    /// que consume stock al completarla.
    /// </summary>
    internal decimal ConsumedUnits(long itemId) =>
        _items.Single(item => item.Id == itemId).Quantity
        - _adjustments
            .Where(adjustment => adjustment.Status == AdjustmentStatus.Confirmed
                && adjustment.SaleItemId == itemId
                && adjustment.Restock
                && (CompletedAt is null || adjustment.ConfirmedAt <= CompletedAt))
            .Sum(adjustment => adjustment.Quantity!.Value);

    /// <summary>
    /// Importe de un ajuste sobre la venta tal como está, o por qué no se admite: la cantidad de la línea,
    /// sumada a la ya ajustada y reintegrada, no puede superar la vendida (RN-09-09), ni el importe el saldo
    /// pendiente. Sin línea, el ajuste es de la venta y vale ese saldo.
    /// </summary>
    private Result<Money> AmountToAdjust(long? saleItemId, decimal? quantity)
    {
        var amount = BalanceAmount;

        if (saleItemId is { } itemId)
        {
            var tally = ConfirmedTally();

            if (!tally.Fits(itemId, RefundedUnits(itemId) + quantity!.Value))
            {
                return Result<Money>.Failure(AdjustmentErrors.ExceedsLineQuantity);
            }

            amount = tally.LineAmount(itemId, quantity.Value);

            if (amount.Amount == 0m)
            {
                return Result<Money>.Failure(AdjustmentErrors.WithoutAmount);
            }
        }

        // Cubre el tope del total (RN-09-11) y los del saldo y lo cobrado (RN-09-13 y RN-09-14).
        return amount.Amount <= 0m || amount.Amount > BalanceAmount.Amount
            ? Result<Money>.Failure(AdjustmentErrors.ExceedsBalance)
            : Result<Money>.Success(amount);
    }

    private IReadOnlyList<AdjustableLine> Lines() =>
        [
            .. _items.Select(item => new AdjustableLine(
                item.Id,
                item.Quantity,
                item.LineTotalAmount,
                item.SaleCombo is { } saleCombo ? ShareOf(saleCombo) : null)),
        ];

    /// <summary>Ajustes confirmados, en el orden en que se confirmaron.</summary>
    private IEnumerable<SaleAdjustment> ConfirmedAdjustments() =>
        _adjustments.Where(adjustment => adjustment.Status == AdjustmentStatus.Confirmed)
            .OrderBy(adjustment => adjustment.ConfirmedAt)
            .ThenBy(adjustment => adjustment.Id);

    private AdjustmentTally ConfirmedTally()
    {
        var tally = new AdjustmentTally(SubtotalAmount, TotalAmount, Lines());

        foreach (var adjustment in ConfirmedAdjustments())
        {
            tally.Add(adjustment.SaleItemId, adjustment.Quantity, adjustment.Amount);
        }

        return tally;
    }

    /// <summary>
    /// Importes que pasan a tener los ajustes confirmados de una venta abierta si cambian sus líneas o
    /// descuentos, o por qué el cambio no se admite. Los de línea siguen a su línea. Una cortesía de la venta
    /// nunca crece al cambiar las líneas: solo se reduce a lo que quede; si cambian los descuentos y la venta
    /// no tenía saldo, la última sigue cubriéndolo.
    /// </summary>
    private Result<IReadOnlyList<(SaleAdjustment, Money)>> AdjustmentsFor(
        IReadOnlyList<AdjustableLine> lines,
        Money subtotal,
        IReadOnlyList<Money> discountAmounts,
        bool discountsChanged = false,
        decimal? comboDiscount = null)
    {
        var amounts = new List<(SaleAdjustment, Money)>();
        var confirmed = ConfirmedAdjustments().ToList();

        if (confirmed.Count == 0)
        {
            return Result<IReadOnlyList<(SaleAdjustment, Money)>>.Success(amounts);
        }

        var total = Money.From(
            subtotal.Amount - discountAmounts.Sum(amount => amount.Amount) - (comboDiscount ?? ComboDiscount()));
        var tally = new AdjustmentTally(subtotal, total, lines);

        foreach (var adjustment in confirmed.Where(candidate => candidate.SaleItemId is not null))
        {
            var itemId = adjustment.SaleItemId!.Value;
            var quantity = adjustment.Quantity!.Value;

            if (!tally.Fits(itemId, quantity))
            {
                return Result<IReadOnlyList<(SaleAdjustment, Money)>>.Failure(
                    SalesErrors.QuantityBelowAdjusted);
            }

            var amount = tally.LineAmount(itemId, quantity);

            if (amount.Amount == 0m)
            {
                return Result<IReadOnlyList<(SaleAdjustment, Money)>>.Failure(SalesErrors.BelowAdjusted);
            }

            tally.Add(itemId, quantity, amount);
            amounts.Add((adjustment, amount));
        }

        var wasSettled = BalanceAmount.Amount == 0m;
        var courtesies = confirmed.Where(candidate => candidate.SaleItemId is null).ToList();

        foreach (var courtesy in courtesies)
        {
            var available = tally.Remaining - PaidAmount.Amount;
            var covers = discountsChanged && wasSettled && courtesy == courtesies[^1];
            var amount = Money.From(covers ? available : Math.Min(courtesy.Amount.Amount, available));

            if (amount.Amount <= 0m)
            {
                return Result<IReadOnlyList<(SaleAdjustment, Money)>>.Failure(SalesErrors.BelowAdjusted);
            }

            tally.Add(null, null, amount);
            amounts.Add((courtesy, amount));
        }

        return tally.Remaining < PaidAmount.Amount
            ? Result<IReadOnlyList<(SaleAdjustment, Money)>>.Failure(SalesErrors.BelowAdjusted)
            : Result<IReadOnlyList<(SaleAdjustment, Money)>>.Success(amounts);
    }

    /// <summary>
    /// Actualiza el importe de las solicitudes pendientes con la venta tal como está. Una que ya no se pueda
    /// calcular conserva el suyo: la confirmación la rechazará.
    /// </summary>
    private void RefreshPendingAdjustments()
    {
        var tally = ConfirmedTally();

        foreach (var adjustment in _adjustments.Where(a => a.Status == AdjustmentStatus.Pending))
        {
            var amount = BalanceAmount;

            if (adjustment.SaleItemId is { } itemId)
            {
                if (!tally.Fits(itemId, RefundedUnits(itemId) + adjustment.Quantity!.Value))
                {
                    continue;
                }

                amount = tally.LineAmount(itemId, adjustment.Quantity.Value);
            }

            if (amount.Amount > 0m)
            {
                adjustment.Recalculate(amount);
            }
        }
    }

    private Result<SaleItem> EditableItem(long itemId)
    {
        if (Status != SaleStatus.Open)
        {
            return SalesErrors.NotOpen;
        }

        var item = _items.SingleOrDefault(candidate => candidate.Id == itemId);

        if (item is null)
        {
            return SalesErrors.ItemNotFound;
        }

        // Las líneas de un combo cambian con él (RN-10-10).
        return item.SaleCombo is null ? item : SalesErrors.ItemInCombo;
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
    /// Importes de los descuentos para un subtotal, o el motivo por el que la venta no los admite: los suyos
    /// o un total por debajo de lo cobrado (RN-08-20).
    /// </summary>
    /// <param name="discounts">Descuentos de la venta.</param>
    /// <param name="subtotal">Subtotal.</param>
    /// <param name="comboDiscount">Descuentos de los combos; sin valor, los actuales.</param>
    private Result<IReadOnlyList<Money>> AmountsFor(
        IEnumerable<Discount> discounts,
        Money subtotal,
        decimal? comboDiscount = null)
    {
        var amounts = DiscountAmounts(discounts, subtotal);

        if (amounts.IsSuccess
            && subtotal.Amount - amounts.Value.Sum(amount => amount.Amount) - (comboDiscount ?? ComboDiscount())
                < PaidAmount.Amount)
        {
            return Result<IReadOnlyList<Money>>.Failure(SalesErrors.BelowPaid);
        }

        return amounts;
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
    /// <param name="amounts">
    /// Importes de los descuentos, en el orden en que están en la lista. Los combos ya tienen el suyo.
    /// </param>
    /// <param name="adjustments">Importes nuevos de los ajustes confirmados.</param>
    /// <param name="now">Fecha del cambio.</param>
    private void SetTotals(
        Money subtotal,
        IReadOnlyList<Money> amounts,
        IReadOnlyList<(SaleAdjustment, Money)> adjustments,
        DateTimeOffset now)
    {
        for (var index = 0; index < _discounts.Count; index++)
        {
            _discounts[index].Recalculate(amounts[index]);
        }

        SubtotalAmount = subtotal;
        // Por RN-10-12 hay descuentos de la venta o combos, no ambos (RN-10-13).
        DiscountAmount = Money.From(amounts.Sum(amount => amount.Amount) + ComboDiscount());
        TotalAmount = Money.From(subtotal.Amount - DiscountAmount.Amount);

        foreach (var (adjustment, amount) in adjustments)
        {
            adjustment.Recalculate(amount);
        }

        RefreshPendingAdjustments();
        UpdatedAt = now;
    }

    private static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
