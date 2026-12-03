using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Cash;

public static class CashErrors
{
    public static readonly DomainError NoOpenSession = DomainError.NotFound(
        "cash.no_open_session",
        "No hay una caja abierta.");

    public static readonly DomainError SessionRequired = DomainError.Conflict(
        "cash.session_required",
        "La operación requiere una caja abierta.");

    public static readonly DomainError SessionAlreadyOpen = DomainError.Conflict(
        "cash.session_already_open",
        "Ya hay una caja abierta.");

    public static readonly DomainError InvalidOpeningAmount = DomainError.Validation(
        "cash.invalid_opening_amount",
        "El monto inicial debe estar entre 0 y 999999999999,99.");

    public static readonly DomainError SummaryAdminOnly = DomainError.Forbidden(
        "cash.summary_admin_only",
        "Solo un administrador puede consultar el resumen de una caja cerrada.");

    public static readonly DomainError SessionNotFound = DomainError.NotFound(
        "cash.session_not_found",
        "La sesión de caja no existe.");

    public static readonly DomainError SessionClosed = DomainError.Conflict(
        "cash.session_closed",
        "La caja está cerrada y no admite operaciones.");

    public static readonly DomainError InvalidCountedAmount = DomainError.Validation(
        "cash.invalid_counted_amount",
        "El monto contado debe estar entre 0 y 999999999999,99.");

    public static readonly DomainError InvalidMovementType = DomainError.Validation(
        "cash.invalid_movement_type",
        "El movimiento debe ser un ingreso o un egreso.");

    public static readonly DomainError InvalidMovementAmount = DomainError.Validation(
        "cash.invalid_movement_amount",
        "El importe debe estar entre 0,01 y 999999999999,99.");

    public static readonly DomainError InvalidMovementDescription = DomainError.Validation(
        "cash.invalid_movement_description",
        $"El motivo es obligatorio y no puede superar los {CashEntry.DescriptionMaxLength} caracteres.");

    public static readonly DomainError InsufficientCash = DomainError.BusinessRule(
        "cash.insufficient_cash",
        "El egreso supera el efectivo disponible en la caja.");

    public static readonly DomainError ExpectedCashOutOfRange = DomainError.BusinessRule(
        "cash.expected_cash_out_of_range",
        "El ingreso dejaría el efectivo de la caja por encima del máximo admitido.");

    public static readonly DomainError PaymentMethodNotFound = DomainError.NotFound(
        "payment_methods.not_found",
        "El medio de pago no existe.");

    public static readonly DomainError PaymentMethodModified = DomainError.Conflict(
        "payment_methods.modified",
        "El medio de pago cambió desde que se leyó. Vuelva a consultarlo e intente de nuevo.");

    public static readonly DomainError PaymentMethodCodeTaken = DomainError.Conflict(
        "payment_methods.code_taken",
        "Ya existe un medio de pago con ese código.");

    public static readonly DomainError PaymentMethodNameTaken = DomainError.Conflict(
        "payment_methods.name_taken",
        "Ya existe un medio de pago con ese nombre.");

    public static readonly DomainError PaymentMethodInactive = DomainError.BusinessRule(
        "payment_methods.inactive",
        "El medio de pago está inactivo.");

    public static readonly DomainError PaymentMethodBalanceLocked = DomainError.BusinessRule(
        "payment_methods.balance_locked",
        "El medio de pago ya se usó: no se puede cambiar si afecta el efectivo.");

    public static readonly DomainError InvalidPaymentMethodCode = DomainError.Validation(
        "payment_methods.invalid_code",
        $"El código es obligatorio y no puede superar los {PaymentMethod.CodeMaxLength} caracteres.");

    public static readonly DomainError InvalidPaymentMethodName = DomainError.Validation(
        "payment_methods.invalid_name",
        $"El nombre es obligatorio y no puede superar los {PaymentMethod.NameMaxLength} caracteres.");
}
