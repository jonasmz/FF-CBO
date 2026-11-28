using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Catalog;

namespace BuenaOnda.Api.Catalog;

/// <summary>Alta de una mesa.</summary>
public sealed record CreateDiningTableRequest(
    [Required(ErrorMessage = "El número de mesa es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "El número de mesa debe ser mayor que 0.")]
    int? TableNumber,
    [MaxLength(80, ErrorMessage = "El nombre no puede superar los 80 caracteres.")]
    string? Name,
    [Required(ErrorMessage = "La capacidad es obligatoria.")]
    [Range(1, 32767, ErrorMessage = "La capacidad debe estar entre 1 y 32767.")]
    int? Capacity);

/// <summary>Reemplaza los datos y el estado de una mesa, con la versión que se leyó.</summary>
public sealed record UpdateDiningTableRequest(
    [Required(ErrorMessage = "El número de mesa es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "El número de mesa debe ser mayor que 0.")]
    int? TableNumber,
    [MaxLength(80, ErrorMessage = "El nombre no puede superar los 80 caracteres.")]
    string? Name,
    [Required(ErrorMessage = "La capacidad es obligatoria.")]
    [Range(1, 32767, ErrorMessage = "La capacidad debe estar entre 1 y 32767.")]
    int? Capacity,
    [Required(ErrorMessage = "El estado es obligatorio.")]
    bool? IsActive,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

/// <summary>Mesa; <c>version</c> se envía al editarla.</summary>
public sealed record DiningTableResponse(
    long Id,
    int TableNumber,
    string? Name,
    int Capacity,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    internal static DiningTableResponse From(DiningTableDetails table) => new(
        table.Id,
        table.TableNumber,
        table.Name,
        table.Capacity,
        table.IsActive,
        table.CreatedAt,
        table.UpdatedAt,
        table.Version);
}
