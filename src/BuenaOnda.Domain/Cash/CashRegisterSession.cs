using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Domain.Cash;

/// <summary>
/// Sesión de la caja, desde la apertura hasta el arqueo. Solo puede haber una abierta (RN-07-01).
/// </summary>
public sealed class CashRegisterSession : Entity<long>
{
    /// <summary>Mayor importe que admite la persistencia.</summary>
    public const decimal MaxAmount = 999_999_999_999.99m;

    // Para reconstruirla desde la persistencia.
    private CashRegisterSession()
    {
    }

    public CashSessionStatus Status { get; private set; }

    public Money OpeningAmount { get; private set; }

    public UserId OpenedByUserId { get; private set; }

    public DateTimeOffset OpenedAt { get; private set; }

    /// <summary>Quién cerró; este dato y los del arqueo solo existen en una sesión cerrada.</summary>
    public UserId? ClosedByUserId { get; private set; }

    public DateTimeOffset? ClosedAt { get; private set; }

    /// <summary>Efectivo que debería haber al cerrar.</summary>
    public Money? ExpectedClosingAmount { get; private set; }

    /// <summary>Efectivo contado al cerrar.</summary>
    public Money? CountedClosingAmount { get; private set; }

    /// <summary>Contado menos esperado.</summary>
    public Money? DifferenceAmount { get; private set; }

    /// <summary>Sesión nueva, abierta.</summary>
    /// <remarks>
    /// El monto inicial no puede ser negativo (RN-07-02) y se redondea a dos decimales. Que no haya otra
    /// sesión abierta lo comprueba quien llama.
    /// </remarks>
    public static Result<CashRegisterSession> Open(decimal openingAmount, UserId openedByUserId, DateTimeOffset now)
    {
        if (openingAmount is < 0 or > MaxAmount)
        {
            return CashErrors.InvalidOpeningAmount;
        }

        return new CashRegisterSession
        {
            Status = CashSessionStatus.Open,
            OpeningAmount = Money.From(openingAmount),
            OpenedByUserId = openedByUserId,
            OpenedAt = now,
        };
    }

    /// <summary>Efectivo que debería haber en la caja: la apertura más los totales de la sesión.</summary>
    public Money ExpectedCash(CashFlow flow)
    {
        ArgumentNullException.ThrowIfNull(flow);
        return Money.From(
            OpeningAmount.Amount + flow.CashPayments.Amount - flow.CashRefunds.Amount + flow.ManualNet.Amount);
    }

    /// <summary>
    /// Cierra la sesión con su arqueo (RN-07-10): guarda el efectivo esperado, el contado y la diferencia,
    /// contado menos esperado. No se reabre (RN-07-03).
    /// </summary>
    /// <remarks>El importe contado se redondea a dos decimales.</remarks>
    /// <param name="countedAmount">Efectivo contado, 0 o más.</param>
    /// <param name="flow">Totales vigentes de la sesión, leídos con ella bloqueada.</param>
    /// <param name="userId">Usuario que cierra.</param>
    /// <param name="now">Fecha del cierre.</param>
    public Result Close(decimal countedAmount, CashFlow flow, UserId userId, DateTimeOffset now)
    {
        if (Status != CashSessionStatus.Open)
        {
            return CashErrors.SessionClosed;
        }

        if (countedAmount is < 0 or > MaxAmount)
        {
            return CashErrors.InvalidCountedAmount;
        }

        var expected = ExpectedCash(flow);
        var counted = Money.From(countedAmount);

        Status = CashSessionStatus.Closed;
        ClosedByUserId = userId;
        ClosedAt = now;
        ExpectedClosingAmount = expected;
        CountedClosingAmount = counted;
        DifferenceAmount = Money.From(counted.Amount - expected.Amount);
        return Result.Success();
    }

    /// <summary>Ingreso o egreso manual de efectivo.</summary>
    /// <remarks>
    /// El importe se redondea a dos decimales y el motivo se recorta. El signo lo asigna el tipo (RN-07-05).
    /// </remarks>
    /// <param name="type">Ingreso o egreso.</param>
    /// <param name="amount">Importe, mayor que 0.</param>
    /// <param name="description">Motivo, obligatorio.</param>
    /// <param name="flow">Totales vigentes de la sesión, leídos con ella bloqueada.</param>
    /// <param name="userId">Usuario que registra.</param>
    /// <param name="now">Fecha del movimiento.</param>
    public Result<CashEntry> RecordMovement(
        CashEntryType type,
        decimal amount,
        string description,
        CashFlow flow,
        UserId userId,
        DateTimeOffset now)
    {
        if (Status != CashSessionStatus.Open)
        {
            return CashErrors.SessionClosed;
        }

        if (type is not (CashEntryType.CashIn or CashEntryType.CashOut))
        {
            return CashErrors.InvalidMovementType;
        }

        if (amount is <= 0 or > MaxAmount || Money.From(amount).Amount == 0)
        {
            return CashErrors.InvalidMovementAmount;
        }

        var reason = description?.Trim() ?? string.Empty;

        if (reason.Length is 0 or > CashEntry.DescriptionMaxLength)
        {
            return CashErrors.InvalidMovementDescription;
        }

        var rounded = Money.From(amount).Amount;
        var signed = type == CashEntryType.CashIn ? rounded : -rounded;
        var resulting = ExpectedCash(flow).Amount + signed;

        // RN-07-06: la caja no podría cerrarse con un esperado negativo.
        if (resulting < 0)
        {
            return CashErrors.InsufficientCash;
        }

        // Tampoco con uno que la persistencia no admite.
        if (resulting > MaxAmount)
        {
            return CashErrors.ExpectedCashOutOfRange;
        }

        return new CashEntry(Id, type, Money.From(signed), reason, userId, now);
    }
}
