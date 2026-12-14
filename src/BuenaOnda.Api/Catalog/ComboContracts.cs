using System.ComponentModel.DataAnnotations;
using BuenaOnda.Api.Public;
using BuenaOnda.Application.Catalog;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Api.Catalog;

/// <summary>Alta de un combo. <c>discountValue</c> es un porcentaje o un importe, según el tipo.</summary>
public sealed record CreateComboRequest(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    string Name,
    [MaxLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
    string? Description,
    [Required(ErrorMessage = "El tipo de descuento es obligatorio.")]
    DiscountType? DiscountType,
    [Required(ErrorMessage = "El valor del descuento es obligatorio.")]
    [Range(typeof(decimal), "0.01", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El valor del descuento debe estar entre 0,01 y 9999999999,99.")]
    decimal? DiscountValue,
    [Required(ErrorMessage = "Los productos son obligatorios.")]
    IReadOnlyList<ComboItemRequest> Items) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        ComboItemRequest.ValidateList(Items, nameof(Items));

    internal IReadOnlyList<ComboLineData> Lines() => ComboItemRequest.ToData(Items);
}

/// <summary>Reemplaza datos, productos y estado de un combo, con la versión que se leyó.</summary>
public sealed record UpdateComboRequest(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    string Name,
    [MaxLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
    string? Description,
    [Required(ErrorMessage = "El tipo de descuento es obligatorio.")]
    DiscountType? DiscountType,
    [Required(ErrorMessage = "El valor del descuento es obligatorio.")]
    [Range(typeof(decimal), "0.01", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El valor del descuento debe estar entre 0,01 y 9999999999,99.")]
    decimal? DiscountValue,
    [Required(ErrorMessage = "Los productos son obligatorios.")]
    IReadOnlyList<ComboItemRequest> Items,
    [Required(ErrorMessage = "El estado es obligatorio.")]
    bool? IsActive,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        ComboItemRequest.ValidateList(Items, nameof(Items));

    internal IReadOnlyList<ComboLineData> Lines() => ComboItemRequest.ToData(Items);
}

/// <summary>Producto del combo y su cantidad.</summary>
public sealed record ComboItemRequest(
    [Required(ErrorMessage = "El producto es obligatorio.")]
    long? MenuItemId,
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(typeof(decimal), "0.001", "999999999.999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "La cantidad debe estar entre 0,001 y 999999999,999.")]
    decimal? Quantity)
{
    // El JSON admite elementos null aunque el tipo no los declare.
    internal static IEnumerable<ValidationResult> ValidateList(
        IReadOnlyList<ComboItemRequest>? items,
        string member) =>
        items is not null && items.Any(item => item is null)
            ? [new ValidationResult("La lista de productos no admite elementos vacíos.", [member])]
            : [];

    internal static IReadOnlyList<ComboLineData> ToData(IReadOnlyList<ComboItemRequest> items) =>
        [.. items.Select(item => new ComboLineData(item.MenuItemId!.Value, item.Quantity!.Value))];
}

/// <summary>Producto de un combo, con su precio de lista actual y si se ofrece.</summary>
public sealed record ComboItemResponse(
    long MenuItemId,
    string Name,
    decimal Quantity,
    decimal UnitPrice,
    bool IsOffered)
{
    internal static ComboItemResponse From(ComboItemDetails item) =>
        new(item.MenuItemId, item.Name, item.Quantity, item.UnitPrice, item.IsOffered);
}

/// <summary>
/// Combo, con precio de lista, descuento y precio final sobre los precios actuales; <c>version</c> se envía
/// al editarlo.
/// </summary>
public sealed record ComboResponse(
    long Id,
    string Name,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    bool IsActive,
    bool IsOffered,
    IReadOnlyList<ComboItemResponse> Items,
    decimal ListPrice,
    decimal DiscountAmount,
    decimal FinalPrice,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version,
    string? ImageUrl)
{
    internal static ComboResponse From(ComboDetails combo) => new(
        combo.Id,
        combo.Name,
        combo.Description,
        combo.DiscountType,
        combo.DiscountValue,
        combo.IsActive,
        combo.IsOffered,
        [.. combo.Items.Select(ComboItemResponse.From)],
        combo.ListPrice,
        combo.DiscountAmount,
        combo.FinalPrice,
        combo.CreatedAt,
        combo.UpdatedAt,
        combo.Version,
        ComboImageUrl.For(combo.Id, combo.ImageUpdatedAt));
}
