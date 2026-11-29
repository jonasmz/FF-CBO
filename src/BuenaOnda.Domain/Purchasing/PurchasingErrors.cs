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

    public static readonly DomainError SupplierInactive = DomainError.BusinessRule(
        "suppliers.inactive",
        "El proveedor está inactivo.");

    public static readonly DomainError PurchaseOrderNotFound = DomainError.NotFound(
        "purchase_orders.not_found",
        "La orden de compra no existe.");

    public static readonly DomainError PurchaseOrderModified = DomainError.Conflict(
        "purchase_orders.modified",
        "La orden de compra cambió desde que se leyó. Vuelva a consultarla e intente de nuevo.");

    public static readonly DomainError PurchaseOrderNotDraft = DomainError.Conflict(
        "purchase_orders.not_draft",
        "Solo una orden en borrador admite cambios.");

    public static readonly DomainError InvalidPurchaseOrderTransition = DomainError.Conflict(
        "purchase_orders.invalid_transition",
        "El estado actual de la orden no admite esta operación.");

    public static readonly DomainError OrderNumberTaken = DomainError.Conflict(
        "purchase_orders.number_taken",
        "Ya existe una orden de compra con ese número.");

    public static readonly DomainError EmptyPurchaseOrder = DomainError.BusinessRule(
        "purchase_orders.empty",
        "La orden no tiene líneas.");

    public static readonly DomainError PurchaseAmountOutOfRange = DomainError.BusinessRule(
        "purchase_orders.amount_out_of_range",
        "El importe supera el máximo admitido.");

    public static readonly DomainError InvalidOrderNumber = DomainError.Validation(
        "purchase_orders.invalid_number",
        $"El número de orden no puede superar los {PurchaseOrder.OrderNumberMaxLength} caracteres.");

    public static readonly DomainError InvalidNotes = DomainError.Validation(
        "purchase_orders.invalid_notes",
        $"Las observaciones no pueden superar los {PurchaseOrder.NotesMaxLength} caracteres.");

    public static readonly DomainError InvalidPurchaseQuantity = DomainError.Validation(
        "purchase_orders.invalid_quantity",
        "La cantidad debe ser mayor que 0.");

    public static readonly DomainError InvalidPurchasePrice = DomainError.Validation(
        "purchase_orders.invalid_unit_price",
        "El precio unitario no puede ser negativo ni superar el máximo admitido.");
}
