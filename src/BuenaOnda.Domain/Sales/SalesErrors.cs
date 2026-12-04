using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Sales;

public static class SalesErrors
{
    public static readonly DomainError SaleNotFound = DomainError.NotFound(
        "sales.not_found",
        "La venta no existe.");

    public static readonly DomainError SaleModified = DomainError.Conflict(
        "sales.modified",
        "La venta cambió desde que se leyó. Vuelva a consultarla e intente de nuevo.");

    public static readonly DomainError NotOpen = DomainError.Conflict(
        "sales.not_open",
        "Solo una venta abierta admite cambios.");

    public static readonly DomainError AlreadyCompleted = DomainError.Conflict(
        "sales.already_completed",
        "La venta ya está completada.");

    public static readonly DomainError WithoutItems = DomainError.BusinessRule(
        "sales.without_items",
        "Una venta sin líneas no se puede completar.");

    public static readonly DomainError TotalNotPositive = DomainError.BusinessRule(
        "sales.total_not_positive",
        "Solo se puede completar una venta con total mayor que 0.");

    public static readonly DomainError HasPayments = DomainError.BusinessRule(
        "sales.has_payments",
        "Una venta con cobros no se puede cancelar.");

    public static readonly DomainError InvalidCancellationReason = DomainError.Validation(
        "sales.invalid_cancellation_reason",
        $"El motivo es obligatorio y no puede superar los {Sale.CancellationReasonMaxLength} caracteres.");

    public static readonly DomainError InvalidDateRange = DomainError.Validation(
        "sales.invalid_date_range",
        "La fecha inicial debe ser anterior a la final.");

    public static readonly DomainError InvalidStatus = DomainError.Validation(
        "sales.invalid_status",
        "El estado debe ser OPEN, COMPLETED o CANCELLED.");

    public static readonly DomainError TableOccupied = DomainError.Conflict(
        "sales.table_occupied",
        "La mesa ya tiene una venta abierta.");

    public static readonly DomainError ItemNotFound = DomainError.NotFound(
        "sales.item_not_found",
        "La línea no existe en esta venta.");

    public static readonly DomainError ItemHasAdjustments = DomainError.BusinessRule(
        "sales.item_has_adjustments",
        "Una línea con anulaciones o cortesías, aun canceladas, no se puede quitar.");

    public static readonly DomainError QuantityBelowAdjusted = DomainError.BusinessRule(
        "sales.quantity_below_adjusted",
        "La cantidad no puede quedar por debajo de la ya anulada o bonificada.");

    public static readonly DomainError BelowAdjusted = DomainError.BusinessRule(
        "sales.below_adjusted",
        "El cambio dejaría la venta por debajo de sus ajustes confirmados y lo cobrado.");

    public static readonly DomainError ProductNotOffered = DomainError.BusinessRule(
        "sales.product_not_offered",
        "El producto no está disponible para la venta.");

    public static readonly DomainError DiscountNotFound = DomainError.NotFound(
        "discounts.not_found",
        "El descuento no existe.");

    public static readonly DomainError DiscountModified = DomainError.Conflict(
        "discounts.modified",
        "El descuento cambió desde que se leyó. Vuelva a consultarlo e intente de nuevo.");

    public static readonly DomainError InvalidDiscountName = DomainError.Validation(
        "discounts.invalid_name",
        $"El nombre es obligatorio y no puede superar los {Discount.NameMaxLength} caracteres.");

    public static readonly DomainError InvalidDiscountValue = DomainError.Validation(
        "discounts.invalid_value",
        "El valor debe ser mayor que 0 y, si es un porcentaje, menor que 100.");

    public static readonly DomainError InvalidDiscountDateRange = DomainError.Validation(
        "discounts.invalid_date_range",
        "La fecha de inicio no puede ser posterior a la de fin.");

    public static readonly DomainError DiscountInactive = DomainError.BusinessRule(
        "sales.discount_inactive",
        "El descuento está inactivo.");

    public static readonly DomainError DiscountNotCurrent = DomainError.BusinessRule(
        "sales.discount_not_current",
        "El descuento no está vigente.");

    public static readonly DomainError DiscountAlreadyApplied = DomainError.Conflict(
        "sales.discount_already_applied",
        "La venta ya tiene ese descuento.");

    public static readonly DomainError DiscountNotApplied = DomainError.NotFound(
        "sales.discount_not_applied",
        "La venta no tiene ese descuento.");

    public static readonly DomainError DiscountsExceedSubtotal = DomainError.BusinessRule(
        "sales.discounts_exceed_subtotal",
        "Los descuentos deben sumar menos que el subtotal de la venta.");

    public static readonly DomainError DiscountWithoutAmount = DomainError.BusinessRule(
        "sales.discount_without_amount",
        "Un descuento no llega a un centavo sobre el subtotal de la venta.");

    public static readonly DomainError NotPayable = DomainError.Conflict(
        "sales.not_payable",
        "Una venta cancelada no admite cobros.");

    public static readonly DomainError InvalidPaymentAmount = DomainError.Validation(
        "sales.invalid_payment_amount",
        "El importe debe estar entre 0,01 y 999999999999,99.");

    public static readonly DomainError InvalidReference = DomainError.Validation(
        "sales.invalid_reference",
        $"La referencia no puede superar los {Payment.ReferenceMaxLength} caracteres.");

    public static readonly DomainError PaymentExceedsBalance = DomainError.BusinessRule(
        "sales.payment_exceeds_balance",
        "El cobro supera el saldo pendiente de la venta.");

    public static readonly DomainError BelowPaid = DomainError.BusinessRule(
        "sales.below_paid",
        "El total de la venta no puede quedar por debajo de lo ya cobrado.");

    public static readonly DomainError AmountOutOfRange = DomainError.BusinessRule(
        "sales.amount_out_of_range",
        "El importe supera el máximo admitido.");

    public static readonly DomainError TableRequired = DomainError.Validation(
        "sales.table_required",
        "Una venta de mesa requiere la mesa.");

    public static readonly DomainError TableNotAllowed = DomainError.Validation(
        "sales.table_not_allowed",
        "Una venta directa no admite mesa.");

    public static readonly DomainError InvalidQuantity = DomainError.Validation(
        "sales.invalid_quantity",
        "La cantidad debe ser mayor que 0.");

    public static readonly DomainError InvalidNotes = DomainError.Validation(
        "sales.invalid_notes",
        $"Las observaciones no pueden superar los {Sale.NotesMaxLength} caracteres.");

    public static readonly DomainError SaleComboNotFound = DomainError.NotFound(
        "sales.combo_not_found",
        "El combo no está en esta venta.");

    public static readonly DomainError ComboNotOffered = DomainError.BusinessRule(
        "sales.combo_not_offered",
        "El combo no está disponible para la venta.");

    public static readonly DomainError ComboDiscountExceeds = DomainError.BusinessRule(
        "sales.combo_discount_exceeds",
        "El descuento del combo debe ser menor que el total de sus productos.");

    public static readonly DomainError ComboWithDiscounts = DomainError.BusinessRule(
        "sales.combo_with_discounts",
        "Los combos y los descuentos de la venta no se combinan.");

    public static readonly DomainError ItemInCombo = DomainError.Conflict(
        "sales.item_in_combo",
        "La línea es parte de un combo: se cambia o se quita el combo entero.");

    public static readonly DomainError InvalidComboQuantity = DomainError.Validation(
        "sales.invalid_combo_quantity",
        "La cantidad de combos debe ser un entero mayor que 0.");
}
