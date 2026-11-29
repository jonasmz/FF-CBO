using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Reintegro de dinero de una venta completada. Solo se crea y se modifica como parte de una
/// <see cref="Sale"/>.
/// </summary>
public sealed class Refund : Entity<long>
{
    public const int ReasonMaxLength = 500;

    private readonly List<RefundItem> _items = [];
    private readonly List<RefundPayment> _payments = [];

    // Para reconstruirlo desde la persistencia.
    private Refund()
    {
    }

    internal Refund(
        long saleId,
        IEnumerable<RefundItem> items,
        string reason,
        UserId createdByUserId,
        DateTimeOffset now)
    {
        SaleId = saleId;
        _items.AddRange(items);
        TotalAmount = Money.From(_items.Sum(item => item.Amount.Amount));
        Reason = reason;
        Status = RefundStatus.Pending;
        CreatedByUserId = createdByUserId;
        CreatedAt = now;
    }

    public long SaleId { get; private set; }

    /// <summary>Suma de las líneas, mayor que 0 (RN-09-16).</summary>
    public Money TotalAmount { get; private set; }

    public string Reason { get; private set; } = null!;

    public RefundStatus Status { get; private set; }

    public UserId CreatedByUserId { get; private set; }

    public UserId? ConfirmedByUserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ConfirmedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Líneas reintegradas, en el orden en que se cargaron.</summary>
    public IReadOnlyList<RefundItem> Items => [.. _items.OrderBy(item => item.Id)];

    /// <summary>Devoluciones de dinero; solo las tiene un reintegro confirmado.</summary>
    public IReadOnlyList<RefundPayment> Payments => [.. _payments.OrderBy(payment => payment.Id)];

    // La venta comprueba antes los límites y las devoluciones.
    internal void Confirm(IEnumerable<RefundPayment> payments, UserId userId, DateTimeOffset now)
    {
        _payments.AddRange(payments);
        Status = RefundStatus.Confirmed;
        ConfirmedByUserId = userId;
        ConfirmedAt = now;
    }

    /// <summary>Cancela una solicitud pendiente: ADMIN o quien la creó (RN-09-03).</summary>
    internal Result Cancel(UserId userId, Role role, DateTimeOffset now)
    {
        if (role != Role.Admin && userId != CreatedByUserId)
        {
            return RefundErrors.CancelNotAllowed;
        }

        if (Status != RefundStatus.Pending)
        {
            return RefundErrors.NotPending;
        }

        Status = RefundStatus.Cancelled;
        CancelledAt = now;
        return Result.Success();
    }
}
