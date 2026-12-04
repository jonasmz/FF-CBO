using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Sales;

public static class AdjustmentErrors
{
    public static readonly DomainError NotFound = DomainError.NotFound(
        "adjustments.not_found",
        "El ajuste no existe.");

    public static readonly DomainError NotPending = DomainError.Conflict(
        "adjustments.not_pending",
        "Solo una solicitud pendiente admite cambios.");

    public static readonly DomainError SaleCancelled = DomainError.Conflict(
        "adjustments.sale_cancelled",
        "Una venta cancelada no admite ajustes.");

    public static readonly DomainError ConfirmNotAllowed = DomainError.Forbidden(
        "adjustments.confirm_not_allowed",
        "La configuración exige la aprobación de un administrador para confirmar.");

    public static readonly DomainError CancelNotAllowed = DomainError.Forbidden(
        "adjustments.cancel_not_allowed",
        "Solo un administrador o quien creó la solicitud puede cancelarla.");

    public static readonly DomainError InvalidReason = DomainError.Validation(
        "adjustments.invalid_reason",
        $"El motivo es obligatorio y no puede superar los {SaleAdjustment.ReasonMaxLength} caracteres.");

    public static readonly DomainError LineRequired = DomainError.Validation(
        "adjustments.line_required",
        "Una anulación de producto requiere la línea y la cantidad.");

    public static readonly DomainError IncompleteLine = DomainError.Validation(
        "adjustments.incomplete_line",
        "La línea y la cantidad se indican juntas.");

    public static readonly DomainError CourtesyWithRestock = DomainError.Validation(
        "adjustments.courtesy_with_restock",
        "Una cortesía no repone stock.");

    public static readonly DomainError InvalidStatus = DomainError.Validation(
        "adjustments.invalid_status",
        "El estado debe ser PENDING, CONFIRMED o CANCELLED.");

    public static readonly DomainError ExceedsLineQuantity = DomainError.BusinessRule(
        "adjustments.exceeds_line_quantity",
        "La cantidad supera la que queda sin ajustar en la línea.");

    public static readonly DomainError ExceedsBalance = DomainError.BusinessRule(
        "adjustments.exceeds_balance",
        "El ajuste supera el saldo pendiente de la venta.");

    public static readonly DomainError WithoutAmount = DomainError.BusinessRule(
        "adjustments.without_amount",
        "El ajuste no llega a un centavo.");
}
