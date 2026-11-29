using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Domain.Cash;

/// <summary>
/// Asiento del libro de caja. No se edita ni elimina: un error se compensa con el movimiento inverso
/// (RN-07-07). Lo crea la sesión (<see cref="CashRegisterSession.RecordMovement"/>).
/// </summary>
public sealed class CashEntry : Entity<long>
{
    public const int DescriptionMaxLength = 500;

    // Para reconstruirlo desde la persistencia.
    private CashEntry()
    {
    }

    internal CashEntry(
        long cashRegisterSessionId,
        CashEntryType entryType,
        Money amount,
        string description,
        UserId recordedByUserId,
        DateTimeOffset occurredAt)
    {
        CashRegisterSessionId = cashRegisterSessionId;
        EntryType = entryType;
        Amount = amount;
        Description = description;
        RecordedByUserId = recordedByUserId;
        OccurredAt = occurredAt;
    }

    public long CashRegisterSessionId { get; private set; }

    public CashEntryType EntryType { get; private set; }

    /// <summary>Importe con signo: positivo entra a la caja (RN-07-04).</summary>
    public Money Amount { get; private set; }

    /// <summary>Detalle del asiento; en un movimiento manual es su motivo.</summary>
    public string? Description { get; private set; }

    public UserId RecordedByUserId { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }
}
