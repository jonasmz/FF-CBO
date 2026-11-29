using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Cash;

namespace BuenaOnda.Api.Cash;

/// <summary>Alta de un medio de pago.</summary>
public sealed record CreatePaymentMethodRequest(
    [Required(ErrorMessage = "El código es obligatorio.")]
    [MaxLength(30, ErrorMessage = "El código no puede superar los 30 caracteres.")]
    string Code,
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(80, ErrorMessage = "El nombre no puede superar los 80 caracteres.")]
    string Name,
    [Required(ErrorMessage = "Debe indicar si afecta el efectivo.")]
    bool? AffectsCashBalance);

/// <summary>Reemplaza los datos y el estado de un medio de pago, con la versión que se leyó.</summary>
public sealed record UpdatePaymentMethodRequest(
    [Required(ErrorMessage = "El código es obligatorio.")]
    [MaxLength(30, ErrorMessage = "El código no puede superar los 30 caracteres.")]
    string Code,
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(80, ErrorMessage = "El nombre no puede superar los 80 caracteres.")]
    string Name,
    [Required(ErrorMessage = "Debe indicar si afecta el efectivo.")]
    bool? AffectsCashBalance,
    [Required(ErrorMessage = "El estado es obligatorio.")]
    bool? IsActive,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

/// <summary>Medio de pago; <c>version</c> se envía al editarlo.</summary>
public sealed record PaymentMethodResponse(
    long Id,
    string Code,
    string Name,
    bool AffectsCashBalance,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    internal static PaymentMethodResponse From(PaymentMethodDetails method) => new(
        method.Id,
        method.Code,
        method.Name,
        method.AffectsCashBalance,
        method.IsActive,
        method.CreatedAt,
        method.UpdatedAt,
        method.Version);
}
