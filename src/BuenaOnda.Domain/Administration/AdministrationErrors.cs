using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Administration;

public static class AdministrationErrors
{
    public static readonly DomainError SettingsModified = DomainError.Conflict(
        "settings.modified",
        "La configuración cambió desde que se leyó. Vuelva a consultarla e intente de nuevo.");

    public static readonly DomainError InvalidRestaurantName = DomainError.Validation(
        "settings.invalid_name",
        $"El nombre es obligatorio y no puede superar los {RestaurantSettings.NameMaxLength} caracteres.");

    public static readonly DomainError InvalidAddress = DomainError.Validation(
        "settings.invalid_address",
        $"La dirección no puede superar los {RestaurantSettings.AddressMaxLength} caracteres.");

    public static readonly DomainError InvalidPhone = DomainError.Validation(
        "settings.invalid_phone",
        $"El teléfono no puede superar los {RestaurantSettings.PhoneMaxLength} caracteres.");

    public static readonly DomainError InvalidEmail = DomainError.Validation(
        "settings.invalid_email",
        $"El correo no puede superar los {RestaurantSettings.EmailMaxLength} caracteres.");

    public static readonly DomainError InvalidCurrencyCode = DomainError.Validation(
        "settings.invalid_currency_code",
        "La moneda es un código de 3 letras.");

    public static readonly DomainError EmployeeNotFound = DomainError.NotFound(
        "employees.not_found",
        "El empleado no existe.");

    public static readonly DomainError EmployeeModified = DomainError.Conflict(
        "employees.modified",
        "El empleado cambió desde que se leyó. Vuelva a consultarlo e intente de nuevo.");

    public static readonly DomainError EmployeeCodeTaken = DomainError.Conflict(
        "employees.code_taken",
        "Ya existe un empleado con ese código.");

    public static readonly DomainError EmployeeAlreadyLinked = DomainError.Conflict(
        "employees.already_linked",
        "El empleado ya está vinculado con otro usuario.");

    public static readonly DomainError EmployeeInactive = DomainError.BusinessRule(
        "employees.inactive",
        "El empleado está inactivo.");

    public static readonly DomainError InvalidEmployeeCode = DomainError.Validation(
        "employees.invalid_code",
        $"El código no puede superar los {Employee.CodeMaxLength} caracteres.");

    public static readonly DomainError InvalidFirstName = DomainError.Validation(
        "employees.invalid_first_name",
        $"El nombre es obligatorio y no puede superar los {Employee.NameMaxLength} caracteres.");

    public static readonly DomainError InvalidLastName = DomainError.Validation(
        "employees.invalid_last_name",
        $"El apellido es obligatorio y no puede superar los {Employee.NameMaxLength} caracteres.");

    public static readonly DomainError InvalidEmployeePhone = DomainError.Validation(
        "employees.invalid_phone",
        $"El teléfono no puede superar los {Employee.PhoneMaxLength} caracteres.");
}
