using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Catalog;

namespace BuenaOnda.Api.Catalog;

/// <summary>Alta de un producto.</summary>
public sealed record CreateMenuItemRequest(
    [Required(ErrorMessage = "La categoría es obligatoria.")]
    long? CategoryId,
    [MaxLength(50, ErrorMessage = "El SKU no puede superar los 50 caracteres.")]
    string? Sku,
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    string Name,
    [MaxLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
    string? Description,
    [Required(ErrorMessage = "El precio es obligatorio.")]
    [Range(typeof(decimal), "0", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El precio debe estar entre 0 y 9999999999,99.")]
    decimal? Price);

/// <summary>Reemplaza los datos de un producto, con la versión que se leyó.</summary>
public sealed record UpdateMenuItemRequest(
    [Required(ErrorMessage = "La categoría es obligatoria.")]
    long? CategoryId,
    [MaxLength(50, ErrorMessage = "El SKU no puede superar los 50 caracteres.")]
    string? Sku,
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    string Name,
    [MaxLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
    string? Description,
    [Required(ErrorMessage = "El precio es obligatorio.")]
    [Range(typeof(decimal), "0", "9999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El precio debe estar entre 0 y 9999999999,99.")]
    decimal? Price,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

/// <summary>Disponibilidad de un producto.</summary>
public sealed record MenuItemAvailabilityRequest(
    [Required(ErrorMessage = "La disponibilidad es obligatoria.")]
    bool? IsAvailable);

/// <summary>
/// Producto; <c>version</c> se envía al editarlo. <c>isOffered</c> indica si se puede vender: está
/// disponible y su categoría activa.
/// </summary>
public sealed record MenuItemResponse(
    long Id,
    long CategoryId,
    string? Sku,
    string Name,
    string? Description,
    decimal Price,
    bool IsAvailable,
    bool IsOffered,
    string? ImageUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    internal static MenuItemResponse From(MenuItemDetails item) => new(
        item.Id,
        item.CategoryId,
        item.Sku,
        item.Name,
        item.Description,
        item.Price,
        item.IsAvailable,
        item.IsOffered,
        Public.MenuItemImageUrl.For(item.Id, item.ImageUpdatedAt),
        item.CreatedAt,
        item.UpdatedAt,
        item.Version);
}
