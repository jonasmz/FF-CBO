using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Cash;

public static class CashErrors
{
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

    public static readonly DomainError InvalidPaymentMethodCode = DomainError.Validation(
        "payment_methods.invalid_code",
        $"El código es obligatorio y no puede superar los {PaymentMethod.CodeMaxLength} caracteres.");

    public static readonly DomainError InvalidPaymentMethodName = DomainError.Validation(
        "payment_methods.invalid_name",
        $"El nombre es obligatorio y no puede superar los {PaymentMethod.NameMaxLength} caracteres.");
}
