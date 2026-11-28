using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Catalog;

namespace BuenaOnda.Api.Catalog;

/// <summary>Alta de una categoría.</summary>
public sealed record CreateCategoryRequest(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    string Name,
    [MaxLength(255, ErrorMessage = "La descripción no puede superar los 255 caracteres.")]
    string? Description);

/// <summary>Reemplaza los datos y el estado de una categoría, con la versión que se leyó.</summary>
public sealed record UpdateCategoryRequest(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    string Name,
    [MaxLength(255, ErrorMessage = "La descripción no puede superar los 255 caracteres.")]
    string? Description,
    [Required(ErrorMessage = "El estado es obligatorio.")]
    bool? IsActive,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

/// <summary>Categoría; <c>version</c> se envía al editarla.</summary>
public sealed record CategoryResponse(
    long Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    internal static CategoryResponse From(CategoryDetails category) => new(
        category.Id,
        category.Name,
        category.Description,
        category.IsActive,
        category.CreatedAt,
        category.UpdatedAt,
        category.Version);
}
