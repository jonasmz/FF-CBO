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
}
