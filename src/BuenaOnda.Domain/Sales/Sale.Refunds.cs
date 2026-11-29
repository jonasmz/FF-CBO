using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Domain.Sales;

/// <content>Reintegros. No cambian los totales ni reabren el saldo: devuelven dinero.</content>
public sealed partial class Sale
{
    private readonly List<Refund> _refunds = [];

    /// <summary>Reintegros, en el orden de sus identificadores.</summary>
    public IReadOnlyList<Refund> Refunds => [.. _refunds.OrderBy(refund => refund.Id)];

    /// <summary>Suma de los reintegros confirmados.</summary>
    public Money RefundedAmount =>
        Money.From(ConfirmedRefunds().Sum(refund => refund.TotalAmount.Amount));

    /// <summary>
    /// Solicita un reintegro, que queda pendiente, en una venta completada (RN-09-15). No toca la caja ni el
    /// stock.
    /// </summary>
    /// <remarks>
    /// Las cantidades se redondean a tres decimales, los importes a dos y el motivo se recorta.
    /// </remarks>
    /// <param name="lines">Líneas a reintegrar, al menos una (RN-09-16).</param>
    /// <param name="reason">Motivo, obligatorio (RN-09-04).</param>
    /// <param name="userId">Usuario que solicita.</param>
    /// <param name="now">Fecha de la solicitud.</param>
    public Result<Refund> RequestRefund(
        IReadOnlyCollection<RefundLine> lines,
        string reason,
        UserId userId,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);

        if (Status != SaleStatus.Completed)
        {
            return RefundErrors.SaleNotCompleted;
        }

        var newReason = reason?.Trim() ?? string.Empty;

        if (newReason.Length is 0 or > Refund.ReasonMaxLength)
        {
            return RefundErrors.InvalidReason;
        }

        if (lines.Count == 0)
        {
            return RefundErrors.WithoutItems;
        }

        var items = new List<RefundItem>();

        foreach (var line in lines)
        {
            if (_items.All(candidate => candidate.Id != line.SaleItemId))
            {
                return SalesErrors.ItemNotFound;
            }

            var quantity = line.Quantity is > 0 and <= SaleItem.MaxQuantity
                ? Math.Round(line.Quantity, SaleItem.QuantityDecimals, MidpointRounding.AwayFromZero)
                : 0m;

            if (quantity == 0m)
            {
                return SalesErrors.InvalidQuantity;
            }

            var unitAmount = line.UnitAmount is > 0 and <= RefundItem.MaxUnitAmount
                ? Money.From(line.UnitAmount)
                : Money.From(0m);

            if (unitAmount.Amount == 0m)
            {
                return RefundErrors.InvalidUnitAmount;
            }

            var amount = Money.From(quantity * unitAmount.Amount);

            if (amount.Amount == 0m)
            {
                return RefundErrors.ItemWithoutAmount;
            }

            items.Add(new RefundItem(
                Id, line.SaleItemId, quantity, unitAmount, amount, line.Restock, now));
        }

        var limits = CheckRefundLimits(items);

        if (limits.IsFailure)
        {
            return limits.Error;
        }

        var refund = new Refund(Id, items, newReason, userId, now);

        _refunds.Add(refund);
        return refund;
    }

    /// <summary>Cancela una solicitud pendiente: ADMIN o quien la creó (RN-09-03).</summary>
    public Result<Refund> CancelRefund(long refundId, UserId userId, Role role, DateTimeOffset now)
    {
        var refund = _refunds.SingleOrDefault(candidate => candidate.Id == refundId);

        if (refund is null)
        {
            return RefundErrors.NotFound;
        }

        var cancelled = refund.Cancel(userId, role, now);

        return cancelled.IsSuccess ? refund : cancelled.Error;
    }

    /// <summary>
    /// Confirma una solicitud pendiente: comprueba de nuevo sus límites (RN-09-05), registra las devoluciones,
    /// que deben sumar su total (RN-09-20), y devuelve el asiento negativo y los retornos de stock. Exige la
    /// caja abierta (RN-09-06).
    /// </summary>
    /// <param name="refundId">Reintegro.</param>
    /// <param name="payments">Devoluciones, por cualquier medio activo.</param>
    /// <param name="session">Sesión de caja abierta.</param>
    /// <param name="flow">Totales vigentes de la sesión, leídos con ella bloqueada.</param>
    /// <param name="movementsByItem">
    /// Consumos y retornos anteriores de cada línea que repone stock, por identificador de línea.
    /// </param>
    /// <param name="userId">Usuario que confirma.</param>
    /// <param name="employeeId">Empleado vinculado con ese usuario, si tiene.</param>
    /// <param name="now">Fecha de la confirmación.</param>
    public Result<RefundConfirmation> ConfirmRefund(
        long refundId,
        IReadOnlyCollection<RefundPaymentLine> payments,
        CashRegisterSession? session,
        CashFlow? flow,
        IReadOnlyDictionary<long, IReadOnlyList<StockMovement>> movementsByItem,
        UserId userId,
        long? employeeId,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(payments);
        ArgumentNullException.ThrowIfNull(movementsByItem);

        var refund = _refunds.SingleOrDefault(candidate => candidate.Id == refundId);

        if (refund is null)
        {
            return RefundErrors.NotFound;
        }

        if (refund.Status != RefundStatus.Pending)
        {
            return RefundErrors.NotPending;
        }

        if (session is null || flow is null)
        {
            return CashErrors.SessionRequired;
        }

        if (session.Status != CashSessionStatus.Open)
        {
            return CashErrors.SessionClosed;
        }

        var limits = CheckRefundLimits(refund.Items);

        if (limits.IsFailure)
        {
            return limits.Error;
        }

        var refunded = RefundPayments(refund, payments, session, flow, userId, now);

        if (refunded.IsFailure)
        {
            return refunded.Error;
        }

        refund.Confirm(refunded.Value, userId, now);
        UpdatedAt = now;

        return new RefundConfirmation(
            refund,
            CashEntry.ForRefund(session.Id, refund, userId, now),
            RefundReturns(refund, movementsByItem, userId, employeeId, now));
    }

    private IEnumerable<Refund> ConfirmedRefunds() =>
        _refunds.Where(refund => refund.Status == RefundStatus.Confirmed);

    /// <summary>Cantidad de una línea en reintegros confirmados.</summary>
    private decimal RefundedUnits(long itemId) =>
        ConfirmedRefunds()
            .SelectMany(refund => refund.Items)
            .Where(item => item.SaleItemId == itemId)
            .Sum(item => item.Quantity);

    // Las solicitudes pendientes no reservan cantidad ni dinero: solo cuenta lo confirmado.
    private Result CheckRefundLimits(IReadOnlyCollection<RefundItem> items)
    {
        var tally = ConfirmedTally();

        foreach (var line in items.GroupBy(item => item.SaleItemId))
        {
            var sold = _items.Single(item => item.Id == line.Key);

            // Anulado, cortesía y reintegrado no superan lo vendido (RN-09-09).
            if (!tally.Fits(line.Key, RefundedUnits(line.Key) + line.Sum(item => item.Quantity)))
            {
                return RefundErrors.ExceedsLineQuantity;
            }

            // Una venta completada tiene total mayor que 0, y su subtotal también (RN-09-18).
            var netUnitPrice = Money.From(
                sold.UnitPrice.Amount * TotalAmount.Amount / SubtotalAmount.Amount);

            if (line.Any(item => item.UnitAmount.Amount > netUnitPrice.Amount))
            {
                return RefundErrors.ExceedsUnitAmount;
            }
        }

        // RN-09-19.
        return items.Sum(item => item.Amount.Amount) > PaidAmount.Amount - RefundedAmount.Amount
            ? RefundErrors.ExceedsCollected
            : Result.Success();
    }

    private static Result<IReadOnlyList<RefundPayment>> RefundPayments(
        Refund refund,
        IReadOnlyCollection<RefundPaymentLine> lines,
        CashRegisterSession session,
        CashFlow flow,
        UserId userId,
        DateTimeOffset now)
    {
        var payments = new List<RefundPayment>();
        var cash = 0m;

        foreach (var line in lines)
        {
            if (!line.Method.IsActive)
            {
                return Result<IReadOnlyList<RefundPayment>>.Failure(CashErrors.PaymentMethodInactive);
            }

            var amount = line.Amount is > 0 and <= MaxAmount ? Money.From(line.Amount) : Money.From(0m);

            if (amount.Amount == 0m)
            {
                return Result<IReadOnlyList<RefundPayment>>.Failure(RefundErrors.InvalidPaymentAmount);
            }

            var reference = Optional(line.Reference);

            if (reference?.Length > Payment.ReferenceMaxLength)
            {
                return Result<IReadOnlyList<RefundPayment>>.Failure(RefundErrors.InvalidReference);
            }

            if (line.Method.AffectsCashBalance)
            {
                cash += amount.Amount;
            }

            payments.Add(new RefundPayment(line.Method.Id, session.Id, amount, reference, userId, now));
        }

        if (payments.Sum(payment => payment.Amount.Amount) != refund.TotalAmount.Amount)
        {
            return Result<IReadOnlyList<RefundPayment>>.Failure(RefundErrors.PaymentsMismatch);
        }

        // RN-09-21.
        return cash > 0m && cash > session.ExpectedCash(flow).Amount
            ? Result<IReadOnlyList<RefundPayment>>.Failure(RefundErrors.InsufficientCash)
            : Result<IReadOnlyList<RefundPayment>>.Success(payments);
    }

    private List<StockMovement> RefundReturns(
        Refund refund,
        IReadOnlyDictionary<long, IReadOnlyList<StockMovement>> movementsByItem,
        UserId userId,
        long? employeeId,
        DateTimeOffset now)
    {
        var returns = new List<StockMovement>();

        foreach (var line in refund.Items.Where(item => item.Restock).GroupBy(item => item.SaleItemId))
        {
            if (!movementsByItem.TryGetValue(line.Key, out var recorded))
            {
                throw new ArgumentException(
                    "Faltan los movimientos de una línea que repone stock.", nameof(movementsByItem));
            }

            // Cada retorno cuenta para el tope de los siguientes.
            var movements = recorded.ToList();

            foreach (var item in line)
            {
                var generated = StockReturn
                    .For(movements, ConsumedUnits(item.SaleItemId), item.Quantity)
                    .Select(returned => StockMovement.RefundReturn(item, returned, userId, employeeId, now))
                    .ToList();

                movements.AddRange(generated);
                returns.AddRange(generated);
            }
        }

        return returns;
    }
}
