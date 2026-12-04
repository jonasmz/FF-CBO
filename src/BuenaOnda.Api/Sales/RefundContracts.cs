using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Api.Sales;

/// <summary>
/// Solicitud de un reintegro. El total es la suma de sus líneas. <c>payments</c>, las devoluciones, solo se usa
/// cuando la configuración no exige aprobación y el reintegro se confirma al crearlo.
/// </summary>
public sealed record RequestRefundRequest(
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [MaxLength(500, ErrorMessage = "El motivo no puede superar los 500 caracteres.")]
    string Reason,
    [Required(ErrorMessage = "Las líneas son obligatorias.")]
    [MinLength(1, ErrorMessage = "Un reintegro tiene al menos una línea.")]
    IReadOnlyList<RefundItemRequest> Items,
    IReadOnlyList<RefundPaymentRequest>? Payments) : IValidatableObject
{
    // El JSON admite elementos null aunque el tipo no los declare.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Items is not null && Items.Any(item => item is null))
        {
            yield return new ValidationResult("La lista de líneas no admite elementos vacíos.", [nameof(Items)]);
        }

        if (Payments is not null && Payments.Any(payment => payment is null))
        {
            yield return new ValidationResult(
                "La lista de devoluciones no admite elementos vacíos.", [nameof(Payments)]);
        }
    }
}

/// <summary>
/// Línea a reintegrar. <c>unitAmount</c> no puede superar el precio de la línea neto de descuentos.
/// </summary>
public sealed record RefundItemRequest(
    [Required(ErrorMessage = "La línea de venta es obligatoria.")]
    long? SaleItemId,
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(typeof(decimal), "0.001", "999999999.999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "La cantidad debe estar entre 0,001 y 999999999,999.")]
    decimal? Quantity,
    [Required(ErrorMessage = "El importe unitario es obligatorio.")]
    [Range(typeof(decimal), "0.01", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El importe unitario debe estar entre 0,01 y 9999999999,99.")]
    decimal? UnitAmount,
    bool? Restock);

/// <summary>Confirmación de un reintegro: sus devoluciones deben sumar el total.</summary>
public sealed record ConfirmRefundRequest(
    [Required(ErrorMessage = "Las devoluciones son obligatorias.")]
    [MinLength(1, ErrorMessage = "Se requiere al menos una devolución.")]
    IReadOnlyList<RefundPaymentRequest> Payments) : IValidatableObject
{
    // El JSON admite elementos null aunque el tipo no los declare.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        Payments is not null && Payments.Any(payment => payment is null)
            ? [new ValidationResult("La lista de devoluciones no admite elementos vacíos.", [nameof(Payments)])]
            : [];
}

/// <summary>Dinero que se devuelve por un medio de pago activo.</summary>
public sealed record RefundPaymentRequest(
    [Required(ErrorMessage = "El medio de pago es obligatorio.")]
    long? PaymentMethodId,
    [Required(ErrorMessage = "El importe es obligatorio.")]
    [Range(typeof(decimal), "0.01", "999999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El importe debe estar entre 0,01 y 999999999999,99.")]
    decimal? Amount,
    [MaxLength(255, ErrorMessage = "La referencia no puede superar los 255 caracteres.")]
    string? Reference);

/// <summary>Reintegro de una venta; los importes siempre son positivos.</summary>
public sealed record RefundResponse(
    long Id,
    long SaleId,
    decimal TotalAmount,
    string Reason,
    RefundStatus Status,
    long CreatedByUserId,
    long? ConfirmedByUserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? CancelledAt,
    IReadOnlyList<RefundItemResponse> Items,
    IReadOnlyList<RefundPaymentResponse> Payments)
{
    internal static RefundResponse From(RefundDetails refund) => new(
        refund.Id,
        refund.SaleId,
        refund.TotalAmount,
        refund.Reason,
        refund.Status,
        refund.CreatedByUserId,
        refund.ConfirmedByUserId,
        refund.CreatedAt,
        refund.ConfirmedAt,
        refund.CancelledAt,
        [
            .. refund.Items.Select(item => new RefundItemResponse(
                item.Id, item.SaleItemId, item.Quantity, item.UnitAmount, item.Amount, item.Restock)),
        ],
        [
            .. refund.Payments.Select(payment => new RefundPaymentResponse(
                payment.Id,
                payment.PaymentMethodId,
                payment.CashRegisterSessionId,
                payment.Amount,
                payment.Reference,
                payment.RecordedByUserId,
                payment.RefundedAt)),
        ]);
}

public sealed record RefundItemResponse(
    long Id,
    long SaleItemId,
    decimal Quantity,
    decimal UnitAmount,
    decimal Amount,
    bool Restock);

public sealed record RefundPaymentResponse(
    long Id,
    long PaymentMethodId,
    long CashRegisterSessionId,
    decimal Amount,
    string? Reference,
    long RecordedByUserId,
    DateTimeOffset RefundedAt);
