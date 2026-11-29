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
}
