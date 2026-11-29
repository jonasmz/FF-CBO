using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Datos de un asiento de caja.
/// </summary>
public sealed record CashEntryDetails(
    long Id,
    long CashRegisterSessionId,
    CashEntryType EntryType,
    decimal Amount,
    string? Description,
    long? SaleId,
    long? SaleAdjustmentId,
    long? SaleRefundId,
    long RecordedByUserId,
    DateTimeOffset OccurredAt)
{
    /// <param name="entry">Asiento ya guardado.</param>
    public static CashEntryDetails From(CashEntry entry) => new(
        entry.Id,
        entry.CashRegisterSessionId,
        entry.EntryType,
        entry.Amount.Amount,
        entry.Description,
        entry.SaleId,
        entry.SaleAdjustmentId,
        entry.SaleRefundId,
        entry.RecordedByUserId.Value,
        entry.OccurredAt);
}
