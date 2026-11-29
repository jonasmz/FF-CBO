using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Purchasing;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Api.Purchasing;

/// <summary>Alta de una orden de compra, en borrador.</summary>
public sealed record CreatePurchaseOrderRequest(
    [Required(ErrorMessage = "El proveedor es obligatorio.")]
    long? SupplierId,
    [MaxLength(50, ErrorMessage = "El número de orden no puede superar los 50 caracteres.")]
    string? OrderNumber,
    DateOnly? OrderDate,
    [MaxLength(1000, ErrorMessage = "Las observaciones no pueden superar los 1000 caracteres.")]
    string? Notes,
    [Required(ErrorMessage = "Las líneas son obligatorias.")]
    IReadOnlyList<PurchaseOrderItemRequest> Items) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        PurchaseOrderItemRequest.ValidateList(Items, nameof(Items));
}

/// <summary>Reemplaza la cabecera y las líneas de un borrador, con la versión que se leyó.</summary>
public sealed record UpdatePurchaseOrderRequest(
    [Required(ErrorMessage = "El proveedor es obligatorio.")]
    long? SupplierId,
    [MaxLength(50, ErrorMessage = "El número de orden no puede superar los 50 caracteres.")]
    string? OrderNumber,
    [Required(ErrorMessage = "La fecha de la orden es obligatoria.")]
    DateOnly? OrderDate,
    [MaxLength(1000, ErrorMessage = "Las observaciones no pueden superar los 1000 caracteres.")]
    string? Notes,
    [Required(ErrorMessage = "Las líneas son obligatorias.")]
    IReadOnlyList<PurchaseOrderItemRequest> Items,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        PurchaseOrderItemRequest.ValidateList(Items, nameof(Items));
}

/// <summary>Línea de compra: cantidad y precio en la unidad base del ingrediente.</summary>
public sealed record PurchaseOrderItemRequest(
    [Required(ErrorMessage = "El ingrediente es obligatorio.")]
    long? IngredientId,
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(typeof(decimal), "0.0001", "9999999999.9999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "La cantidad debe estar entre 0,0001 y 9999999999,9999.")]
    decimal? Quantity,
    [Required(ErrorMessage = "El precio unitario es obligatorio.")]
    [Range(typeof(decimal), "0", "9999999999.9999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El precio unitario debe estar entre 0 y 9999999999,9999.")]
    decimal? UnitPrice)
{
    // El JSON admite elementos null aunque el tipo no los declare.
    internal static IEnumerable<ValidationResult> ValidateList(
        IReadOnlyList<PurchaseOrderItemRequest>? items,
        string member) =>
        items is not null && items.Any(item => item is null)
            ? [new ValidationResult("La lista de líneas no admite elementos vacíos.", [member])]
            : [];
}

/// <summary>Cabecera de una orden de compra, como aparece en el listado.</summary>
public sealed record PurchaseOrderSummaryResponse(
    long Id,
    long SupplierId,
    string? OrderNumber,
    DateOnly OrderDate,
    PurchaseOrderStatus Status,
    decimal TotalAmount,
    string? Notes,
    long CreatedByUserId,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    internal static PurchaseOrderSummaryResponse From(PurchaseOrderSummary order) => new(
        order.Id,
        order.SupplierId,
        order.OrderNumber,
        order.OrderDate,
        order.Status,
        order.TotalAmount,
        order.Notes,
        order.CreatedByUserId,
        order.ReceivedAt,
        order.CreatedAt,
        order.UpdatedAt,
        order.Version);
}

/// <summary>Orden de compra con sus líneas; <c>version</c> se envía al editarla.</summary>
public sealed record PurchaseOrderResponse(
    long Id,
    long SupplierId,
    string? OrderNumber,
    DateOnly OrderDate,
    PurchaseOrderStatus Status,
    decimal TotalAmount,
    string? Notes,
    long CreatedByUserId,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version,
    IReadOnlyList<PurchaseOrderItemResponse> Items)
{
    internal static PurchaseOrderResponse From(PurchaseOrderDetails order) => new(
        order.Header.Id,
        order.Header.SupplierId,
        order.Header.OrderNumber,
        order.Header.OrderDate,
        order.Header.Status,
        order.Header.TotalAmount,
        order.Header.Notes,
        order.Header.CreatedByUserId,
        order.Header.ReceivedAt,
        order.Header.CreatedAt,
        order.Header.UpdatedAt,
        order.Header.Version,
        [
            .. order.Items.Select(item => new PurchaseOrderItemResponse(
                item.Id, item.IngredientId, item.Quantity, item.UnitPrice, item.LineTotalAmount)),
        ]);
}

/// <summary>Línea de una orden de compra.</summary>
public sealed record PurchaseOrderItemResponse(
    long Id,
    long IngredientId,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotalAmount);
