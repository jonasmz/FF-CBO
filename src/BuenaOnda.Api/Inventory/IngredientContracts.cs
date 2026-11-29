using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Inventory;

namespace BuenaOnda.Api.Inventory;

/// <summary>Alta de un ingrediente.</summary>
public sealed record CreateIngredientRequest(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    string Name,
    [Required(ErrorMessage = "La unidad base es obligatoria.")]
    [MaxLength(20, ErrorMessage = "La unidad base no puede superar los 20 caracteres.")]
    string BaseUnit,
    [Required(ErrorMessage = "El costo unitario es obligatorio.")]
    [Range(typeof(decimal), "0", "9999999999.9999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El costo unitario debe estar entre 0 y 9999999999,9999.")]
    decimal? UnitPrice);

/// <summary>Reemplaza los datos y el estado de un ingrediente, con la versión que se leyó.</summary>
public sealed record UpdateIngredientRequest(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    string Name,
    [Required(ErrorMessage = "La unidad base es obligatoria.")]
    [MaxLength(20, ErrorMessage = "La unidad base no puede superar los 20 caracteres.")]
    string BaseUnit,
    [Required(ErrorMessage = "El costo unitario es obligatorio.")]
    [Range(typeof(decimal), "0", "9999999999.9999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El costo unitario debe estar entre 0 y 9999999999,9999.")]
    decimal? UnitPrice,
    [Required(ErrorMessage = "El estado es obligatorio.")]
    bool? IsActive,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

/// <summary>
/// Ingrediente; <c>version</c> se envía al editarlo. <c>stockQuantity</c> es de solo lectura: solo cambia
/// mediante movimientos de stock.
/// </summary>
public sealed record IngredientResponse(
    long Id,
    string Name,
    string BaseUnit,
    decimal UnitPrice,
    decimal StockQuantity,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    internal static IngredientResponse From(IngredientDetails ingredient) => new(
        ingredient.Id,
        ingredient.Name,
        ingredient.BaseUnit,
        ingredient.UnitPrice,
        ingredient.StockQuantity,
        ingredient.IsActive,
        ingredient.CreatedAt,
        ingredient.UpdatedAt,
        ingredient.Version);
}
