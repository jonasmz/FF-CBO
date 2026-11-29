using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Api.Sales;

/// <summary>
/// Solicitud de una anulación o cortesía. PRODUCT_VOID exige <c>saleItemId</c> y <c>quantity</c>; una COURTESY
/// sin ellos es de la venta. El importe lo calcula el sistema.
/// </summary>
public sealed record RequestAdjustmentRequest(
    [Required(ErrorMessage = "El tipo de ajuste es obligatorio.")]
    AdjustmentType? AdjustmentType,
    long? SaleItemId,
    [Range(typeof(decimal), "0.001", "999999999.999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "La cantidad debe estar entre 0,001 y 999999999,999.")]
    decimal? Quantity,
    bool? Restock,
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [MaxLength(500, ErrorMessage = "El motivo no puede superar los 500 caracteres.")]
    string Reason);

/// <summary>Anulación o cortesía de una venta; <c>amount</c> siempre es positivo.</summary>
public sealed record AdjustmentResponse(
    long Id,
    long SaleId,
    long? SaleItemId,
    AdjustmentType AdjustmentType,
    decimal? Quantity,
    decimal Amount,
    bool Restock,
    string Reason,
    AdjustmentStatus Status,
    long CreatedByUserId,
    long? ConfirmedByUserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? CancelledAt)
{
    internal static AdjustmentResponse From(AdjustmentDetails adjustment) => new(
        adjustment.Id,
        adjustment.SaleId,
        adjustment.SaleItemId,
        adjustment.AdjustmentType,
        adjustment.Quantity,
        adjustment.Amount,
        adjustment.Restock,
        adjustment.Reason,
        adjustment.Status,
        adjustment.CreatedByUserId,
        adjustment.ConfirmedByUserId,
        adjustment.CreatedAt,
        adjustment.ConfirmedAt,
        adjustment.CancelledAt);
}
