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

    public static readonly DomainError TableOccupied = DomainError.Conflict(
        "sales.table_occupied",
        "La mesa ya tiene una venta abierta.");

    public static readonly DomainError ItemNotFound = DomainError.NotFound(
        "sales.item_not_found",
        "La línea no existe en esta venta.");

    public static readonly DomainError ProductNotOffered = DomainError.BusinessRule(
        "sales.product_not_offered",
        "El producto no está disponible para la venta.");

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
}
