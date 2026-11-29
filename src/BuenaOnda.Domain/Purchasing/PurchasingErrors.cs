using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Purchasing;

public static class PurchasingErrors
{
    public static readonly DomainError SupplierNotFound = DomainError.NotFound(
        "suppliers.not_found",
        "El proveedor no existe.");

    public static readonly DomainError SupplierModified = DomainError.Conflict(
        "suppliers.modified",
        "El proveedor cambió desde que se leyó. Vuelva a consultarlo e intente de nuevo.");

    public static readonly DomainError InvalidSupplierName = DomainError.Validation(
        "suppliers.invalid_name",
        $"El nombre es obligatorio y no puede superar los {Supplier.NameMaxLength} caracteres.");

    public static readonly DomainError InvalidContactName = DomainError.Validation(
        "suppliers.invalid_contact_name",
        $"El nombre de contacto no puede superar los {Supplier.ContactNameMaxLength} caracteres.");

    public static readonly DomainError InvalidSupplierPhone = DomainError.Validation(
        "suppliers.invalid_phone",
        $"El teléfono no puede superar los {Supplier.PhoneMaxLength} caracteres.");

    public static readonly DomainError InvalidSupplierEmail = DomainError.Validation(
        "suppliers.invalid_email",
        $"El correo no puede superar los {Supplier.EmailMaxLength} caracteres.");

    public static readonly DomainError InvalidSupplierAddress = DomainError.Validation(
        "suppliers.invalid_address",
        $"La dirección no puede superar los {Supplier.AddressMaxLength} caracteres.");
}
