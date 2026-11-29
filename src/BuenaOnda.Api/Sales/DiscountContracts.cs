using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Api.Sales;

/// <summary>Alta de un descuento. <c>value</c> es un porcentaje o un importe, según el tipo.</summary>
public sealed record CreateDiscountRequest(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    string Name,
    [Required(ErrorMessage = "El tipo de descuento es obligatorio.")]
    DiscountType? DiscountType,
    [Required(ErrorMessage = "El valor es obligatorio.")]
    [Range(typeof(decimal), "0.01", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El valor debe estar entre 0,01 y 9999999999,99.")]
    decimal? Value,
    DateOnly? StartDate,
    DateOnly? EndDate);

/// <summary>Reemplaza los datos y el estado de un descuento, con la versión que se leyó.</summary>
public sealed record UpdateDiscountRequest(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    string Name,
    [Required(ErrorMessage = "El tipo de descuento es obligatorio.")]
    DiscountType? DiscountType,
    [Required(ErrorMessage = "El valor es obligatorio.")]
    [Range(typeof(decimal), "0.01", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El valor debe estar entre 0,01 y 9999999999,99.")]
    decimal? Value,
    DateOnly? StartDate,
    DateOnly? EndDate,
    [Required(ErrorMessage = "El estado es obligatorio.")]
    bool? IsActive,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

/// <summary>Descuento; <c>version</c> se envía al editarlo.</summary>
public sealed record DiscountResponse(
    long Id,
    string Name,
    DiscountType DiscountType,
    decimal Value,
    DateOnly? StartDate,
    DateOnly? EndDate,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    internal static DiscountResponse From(DiscountDetails discount) => new(
        discount.Id,
        discount.Name,
        discount.DiscountType,
        discount.Value,
        discount.StartDate,
        discount.EndDate,
        discount.IsActive,
        discount.CreatedAt,
        discount.UpdatedAt,
        discount.Version);
}
