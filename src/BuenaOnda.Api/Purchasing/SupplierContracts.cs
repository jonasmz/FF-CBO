using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Purchasing;

namespace BuenaOnda.Api.Purchasing;

/// <summary>Alta de un proveedor.</summary>
public sealed record CreateSupplierRequest(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    string Name,
    [MaxLength(120, ErrorMessage = "El nombre de contacto no puede superar los 120 caracteres.")]
    string? ContactName,
    [MaxLength(30, ErrorMessage = "El teléfono no puede superar los 30 caracteres.")]
    string? Phone,
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [MaxLength(320, ErrorMessage = "El correo no puede superar los 320 caracteres.")]
    string? Email,
    [MaxLength(255, ErrorMessage = "La dirección no puede superar los 255 caracteres.")]
    string? Address);

/// <summary>Reemplaza los datos y el estado de un proveedor, con la versión que se leyó.</summary>
public sealed record UpdateSupplierRequest(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    string Name,
    [MaxLength(120, ErrorMessage = "El nombre de contacto no puede superar los 120 caracteres.")]
    string? ContactName,
    [MaxLength(30, ErrorMessage = "El teléfono no puede superar los 30 caracteres.")]
    string? Phone,
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [MaxLength(320, ErrorMessage = "El correo no puede superar los 320 caracteres.")]
    string? Email,
    [MaxLength(255, ErrorMessage = "La dirección no puede superar los 255 caracteres.")]
    string? Address,
    [Required(ErrorMessage = "El estado es obligatorio.")]
    bool? IsActive,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

/// <summary>Proveedor; <c>version</c> se envía al editarlo.</summary>
public sealed record SupplierResponse(
    long Id,
    string Name,
    string? ContactName,
    string? Phone,
    string? Email,
    string? Address,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    internal static SupplierResponse From(SupplierDetails supplier) => new(
        supplier.Id,
        supplier.Name,
        supplier.ContactName,
        supplier.Phone,
        supplier.Email,
        supplier.Address,
        supplier.IsActive,
        supplier.CreatedAt,
        supplier.UpdatedAt,
        supplier.Version);
}
