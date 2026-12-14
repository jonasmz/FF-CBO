using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Api.Sales;

/// <summary>Apertura de una venta. <c>tableId</c> es obligatorio en TABLE y no se admite en DIRECT.</summary>
public sealed record OpenSaleRequest(
    [Required(ErrorMessage = "El tipo de venta es obligatorio.")]
    SaleType? SaleType,
    long? TableId,
    long? EmployeeId,
    [MaxLength(1000, ErrorMessage = "Las observaciones no pueden superar los 1000 caracteres.")]
    string? Notes);

/// <summary>Reemplaza el empleado y las observaciones, con la versión que se leyó.</summary>
public sealed record UpdateSaleRequest(
    long? EmployeeId,
    [MaxLength(1000, ErrorMessage = "Las observaciones no pueden superar los 1000 caracteres.")]
    string? Notes,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

/// <summary>Línea nueva. El nombre y el precio salen del producto.</summary>
public sealed record AddSaleItemRequest(
    [Required(ErrorMessage = "El producto es obligatorio.")]
    long? MenuItemId,
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(typeof(decimal), "0.001", "999999999.999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "La cantidad debe estar entre 0,001 y 999999999,999.")]
    decimal? Quantity,
    [MaxLength(1000, ErrorMessage = "Las observaciones no pueden superar los 1000 caracteres.")]
    string? Notes);

/// <summary>Reemplaza la cantidad y las observaciones de una línea, con la versión leída de la venta.</summary>
public sealed record UpdateSaleItemRequest(
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(typeof(decimal), "0.001", "999999999.999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "La cantidad debe estar entre 0,001 y 999999999,999.")]
    decimal? Quantity,
    [MaxLength(1000, ErrorMessage = "Las observaciones no pueden superar los 1000 caracteres.")]
    string? Notes,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

/// <summary>Línea de una venta.</summary>
public sealed record SaleItemResponse(
    long Id,
    long MenuItemId,
    string ItemName,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotalAmount,
    string? Notes,
    long? SaleComboId);

/// <summary>Combo que se agrega a una venta.</summary>
public sealed record AddSaleComboRequest(
    [Required(ErrorMessage = "El combo es obligatorio.")]
    long? ComboId,
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(1, 999_999, ErrorMessage = "La cantidad debe ser un entero entre 1 y 999999.")]
    int? Quantity);

/// <summary>Nueva cantidad de un combo de la venta.</summary>
public sealed record UpdateSaleComboRequest(
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(1, 999_999, ErrorMessage = "La cantidad debe ser un entero entre 1 y 999999.")]
    int? Quantity);

/// <summary>
/// Combo de una venta: <c>listAmount</c> suma sus líneas y <c>totalAmount</c> le resta el descuento.
/// </summary>
public sealed record SaleComboResponse(
    long SaleComboId,
    long ComboId,
    string Name,
    int Quantity,
    decimal ListAmount,
    decimal DiscountAmount,
    decimal TotalAmount);

/// <summary>Descuento que se aplica a una venta.</summary>
public sealed record ApplyDiscountRequest(
    [Required(ErrorMessage = "El descuento es obligatorio.")]
    long? DiscountId);

/// <summary>Descuento aplicado a una venta.</summary>
public sealed record SaleDiscountResponse(long DiscountId, string Name, decimal AppliedAmount);

/// <summary>Cobro de una venta. <c>amount</c> es lo aplicado a la venta, sin el vuelto.</summary>
public sealed record RecordPaymentRequest(
    [Required(ErrorMessage = "El medio de pago es obligatorio.")]
    long? PaymentMethodId,
    [Required(ErrorMessage = "El importe es obligatorio.")]
    [Range(typeof(decimal), "0.01", "999999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El importe debe estar entre 0,01 y 999999999999,99.")]
    decimal? Amount,
    [MaxLength(255, ErrorMessage = "La referencia no puede superar los 255 caracteres.")]
    string? Reference);

/// <summary>Cobro registrado.</summary>
public sealed record PaymentResponse(
    long Id,
    long PaymentMethodId,
    long CashRegisterSessionId,
    decimal Amount,
    string? Reference,
    long RecordedByUserId,
    DateTimeOffset PaidAt);

/// <summary>Cancelación de una venta abierta.</summary>
public sealed record CancelSaleRequest(
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [MaxLength(500, ErrorMessage = "El motivo no puede superar los 500 caracteres.")]
    string Reason);

/// <summary>Venta en un listado, sin líneas, descuentos ni cobros.</summary>
public sealed record SaleSummaryResponse(
    long Id,
    SaleType SaleType,
    SaleStatus Status,
    long? TableId,
    long? EmployeeId,
    long CreatedByUserId,
    decimal SubtotalAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal BalanceAmount,
    DateTimeOffset OpenedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CancelledAt)
{
    internal static SaleSummaryResponse From(SaleSummary sale) => new(
        sale.Id,
        sale.SaleType,
        sale.Status,
        sale.TableId,
        sale.EmployeeId,
        sale.CreatedByUserId,
        sale.SubtotalAmount,
        sale.DiscountAmount,
        sale.TotalAmount,
        sale.PaidAmount,
        sale.BalanceAmount,
        sale.OpenedAt,
        sale.CompletedAt,
        sale.CancelledAt);
}

/// <summary>Venta con sus líneas, combos, descuentos y cobros; <c>version</c> se envía al editarla.</summary>
public sealed record SaleResponse(
    long Id,
    SaleType SaleType,
    SaleStatus Status,
    long? TableId,
    long? EmployeeId,
    long CreatedByUserId,
    decimal SubtotalAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal BalanceAmount,
    string? Notes,
    DateTimeOffset OpenedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CancelledAt,
    string? CancellationReason,
    DateTimeOffset UpdatedAt,
    string Version,
    IReadOnlyList<SaleItemResponse> Items,
    IReadOnlyList<SaleComboResponse> Combos,
    IReadOnlyList<SaleDiscountResponse> Discounts,
    IReadOnlyList<PaymentResponse> Payments)
{
    internal static SaleResponse From(SaleDetails sale) => new(
        sale.Id,
        sale.SaleType,
        sale.Status,
        sale.TableId,
        sale.EmployeeId,
        sale.CreatedByUserId,
        sale.SubtotalAmount,
        sale.DiscountAmount,
        sale.TotalAmount,
        sale.PaidAmount,
        sale.BalanceAmount,
        sale.Notes,
        sale.OpenedAt,
        sale.CompletedAt,
        sale.CancelledAt,
        sale.CancellationReason,
        sale.UpdatedAt,
        sale.Version,
        [
            .. sale.Items.Select(item => new SaleItemResponse(
                item.Id,
                item.MenuItemId,
                item.ItemName,
                item.Quantity,
                item.UnitPrice,
                item.LineTotalAmount,
                item.Notes,
                item.SaleComboId)),
        ],
        [
            .. sale.Combos.Select(saleCombo => new SaleComboResponse(
                saleCombo.SaleComboId,
                saleCombo.ComboId,
                saleCombo.Name,
                saleCombo.Quantity,
                saleCombo.ListAmount,
                saleCombo.DiscountAmount,
                saleCombo.TotalAmount)),
        ],
        [
            .. sale.Discounts.Select(applied => new SaleDiscountResponse(
                applied.DiscountId, applied.Name, applied.AppliedAmount)),
        ],
        [
            .. sale.Payments.Select(payment => new PaymentResponse(
                payment.Id,
                payment.PaymentMethodId,
                payment.CashRegisterSessionId,
                payment.Amount,
                payment.Reference,
                payment.RecordedByUserId,
                payment.PaidAt)),
        ]);
}

/// <summary>Mesa y, si está ocupada, su venta abierta.</summary>
public sealed record TableOccupancyResponse(
    long TableId,
    int TableNumber,
    string? Name,
    short Capacity,
    bool IsActive,
    bool IsOccupied,
    long? OpenSaleId)
{
    internal static TableOccupancyResponse From(TableOccupancy table) => new(
        table.TableId,
        table.TableNumber,
        table.Name,
        table.Capacity,
        table.IsActive,
        table.OpenSaleId is not null,
        table.OpenSaleId);
}
