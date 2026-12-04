using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Sales;

public static class RefundErrors
{
    public static readonly DomainError NotFound = DomainError.NotFound(
        "refunds.not_found",
        "El reintegro no existe.");

    public static readonly DomainError NotPending = DomainError.Conflict(
        "refunds.not_pending",
        "Solo una solicitud pendiente admite cambios.");

    public static readonly DomainError SaleNotCompleted = DomainError.Conflict(
        "refunds.sale_not_completed",
        "Solo una venta completada admite reintegros.");

    public static readonly DomainError ConfirmNotAllowed = DomainError.Forbidden(
        "refunds.confirm_not_allowed",
        "La configuración exige la aprobación de un administrador para confirmar.");

    public static readonly DomainError CancelNotAllowed = DomainError.Forbidden(
        "refunds.cancel_not_allowed",
        "Solo un administrador o quien creó la solicitud puede cancelarla.");

    public static readonly DomainError InvalidReason = DomainError.Validation(
        "refunds.invalid_reason",
        $"El motivo es obligatorio y no puede superar los {Refund.ReasonMaxLength} caracteres.");

    public static readonly DomainError WithoutItems = DomainError.Validation(
        "refunds.without_items",
        "Un reintegro tiene al menos una línea.");

    public static readonly DomainError InvalidUnitAmount = DomainError.Validation(
        "refunds.invalid_unit_amount",
        "El importe unitario debe estar entre 0,01 y 9999999999,99.");

    public static readonly DomainError ItemWithoutAmount = DomainError.BusinessRule(
        "refunds.item_without_amount",
        "Una línea del reintegro no llega a un centavo.");

    public static readonly DomainError InvalidStatus = DomainError.Validation(
        "refunds.invalid_status",
        "El estado debe ser PENDING, CONFIRMED o CANCELLED.");

    public static readonly DomainError ExceedsLineQuantity = DomainError.BusinessRule(
        "refunds.exceeds_line_quantity",
        "La cantidad supera la que queda sin anular, bonificar ni reintegrar en la línea.");

    public static readonly DomainError ExceedsUnitAmount = DomainError.BusinessRule(
        "refunds.exceeds_unit_amount",
        "El importe unitario supera el precio de la línea neto de descuentos.");

    public static readonly DomainError ExceedsCollected = DomainError.BusinessRule(
        "refunds.exceeds_collected",
        "El reintegro supera lo cobrado y aún no devuelto.");

    public static readonly DomainError InvalidPaymentAmount = DomainError.Validation(
        "refunds.invalid_payment_amount",
        "Cada devolución debe estar entre 0,01 y 999999999999,99.");

    public static readonly DomainError InvalidReference = DomainError.Validation(
        "refunds.invalid_reference",
        $"La referencia no puede superar los {Payment.ReferenceMaxLength} caracteres.");

    public static readonly DomainError PaymentsMismatch = DomainError.BusinessRule(
        "refunds.payments_mismatch",
        "Las devoluciones deben sumar el total del reintegro.");

    public static readonly DomainError InsufficientCash = DomainError.BusinessRule(
        "refunds.insufficient_cash",
        "La devolución supera el efectivo disponible en la caja.");
}
