using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Cash;
using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Api.Cash;

/// <summary>
/// Movimiento manual de efectivo. <c>amount</c> siempre es positivo: <c>entryType</c> define si suma o resta.
/// </summary>
public sealed record RecordCashMovementRequest(
    [Required(ErrorMessage = "El tipo de movimiento es obligatorio.")]
    CashEntryType? EntryType,
    [Required(ErrorMessage = "El importe es obligatorio.")]
    [Range(typeof(decimal), "0.01", "999999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El importe debe estar entre 0,01 y 999999999999,99.")]
    decimal? Amount,
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [MaxLength(500, ErrorMessage = "El motivo no puede superar los 500 caracteres.")]
    string Description);

/// <summary>
/// Asiento de caja; <c>amount</c> es negativo cuando resta. Un asiento <c>SALE</c> indica su venta en
/// <c>saleId</c>; uno <c>PRODUCT_VOID</c> o <c>COURTESY</c>, su ajuste en <c>saleAdjustmentId</c>; uno
/// <c>REFUND</c>, su reintegro en <c>saleRefundId</c>. Ninguno de ellos tiene descripción.
/// </summary>
public sealed record CashEntryResponse(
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
    internal static CashEntryResponse From(CashEntryDetails entry) => new(
        entry.Id,
        entry.CashRegisterSessionId,
        entry.EntryType,
        entry.Amount,
        entry.Description,
        entry.SaleId,
        entry.SaleAdjustmentId,
        entry.SaleRefundId,
        entry.RecordedByUserId,
        entry.OccurredAt);
}
