using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Anulación de un producto o cortesía. Solo se crea y se modifica como parte de una <see cref="Sale"/>.
/// </summary>
public sealed class SaleAdjustment : Entity<long>
{
    public const int ReasonMaxLength = 500;

    // Para reconstruirlo desde la persistencia.
    private SaleAdjustment()
    {
    }

    internal SaleAdjustment(
        long saleId,
        AdjustmentType adjustmentType,
        long? saleItemId,
        decimal? quantity,
        Money amount,
        bool restock,
        string reason,
        UserId createdByUserId,
        DateTimeOffset now)
    {
        SaleId = saleId;
        AdjustmentType = adjustmentType;
        SaleItemId = saleItemId;
        Quantity = quantity;
        Amount = amount;
        Restock = restock;
        Reason = reason;
        Status = AdjustmentStatus.Pending;
        CreatedByUserId = createdByUserId;
        CreatedAt = now;
    }

    public long SaleId { get; private set; }

    /// <summary>Línea ajustada; <c>null</c> en una cortesía de la venta.</summary>
    public long? SaleItemId { get; private set; }

    public AdjustmentType AdjustmentType { get; private set; }

    /// <summary>Cantidad ajustada de la línea; <c>null</c> en una cortesía de la venta.</summary>
    public decimal? Quantity { get; private set; }

    /// <summary>
    /// Importe del ajuste, mayor que 0. Lo calcula el sistema y queda fijo al crear su asiento.
    /// </summary>
    public Money Amount { get; private set; }

    /// <summary>Si la anulación repone stock (RN-09-08).</summary>
    public bool Restock { get; private set; }

    public string Reason { get; private set; } = null!;

    public AdjustmentStatus Status { get; private set; }

    public UserId CreatedByUserId { get; private set; }

    public UserId? ConfirmedByUserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ConfirmedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    internal void Recalculate(Money amount) => Amount = amount;

    // La venta comprueba antes los límites.
    internal void Confirm(Money amount, UserId userId, DateTimeOffset now)
    {
        Amount = amount;
        Status = AdjustmentStatus.Confirmed;
        ConfirmedByUserId = userId;
        ConfirmedAt = now;
    }

    // Al cancelar la venta, sus solicitudes pendientes ya no se pueden confirmar.
    internal void CancelWithSale(DateTimeOffset now)
    {
        Status = AdjustmentStatus.Cancelled;
        CancelledAt = now;
    }

    /// <summary>Cancela una solicitud pendiente: ADMIN o quien la creó (RN-09-03).</summary>
    internal Result Cancel(UserId userId, Role role, DateTimeOffset now)
    {
        if (role != Role.Admin && userId != CreatedByUserId)
        {
            return AdjustmentErrors.CancelNotAllowed;
        }

        if (Status != AdjustmentStatus.Pending)
        {
            return AdjustmentErrors.NotPending;
        }

        Status = AdjustmentStatus.Cancelled;
        CancelledAt = now;
        return Result.Success();
    }
}
