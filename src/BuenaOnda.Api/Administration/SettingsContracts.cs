using System.ComponentModel.DataAnnotations;
using System.Globalization;
using BuenaOnda.Domain.Administration;

namespace BuenaOnda.Api.Administration;

/// <summary>Reemplaza la configuración, con la versión que se leyó.</summary>
public sealed record UpdateSettingsRequest(
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    string Name,
    [MaxLength(255, ErrorMessage = "La dirección no puede superar los 255 caracteres.")]
    string? Address,
    [MaxLength(30, ErrorMessage = "El teléfono no puede superar los 30 caracteres.")]
    string? Phone,
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [MaxLength(320, ErrorMessage = "El correo no puede superar los 320 caracteres.")]
    string? Email,
    [Required(ErrorMessage = "La moneda es obligatoria.")]
    [RegularExpression("^[A-Za-z]{3}$", ErrorMessage = "La moneda es un código de 3 letras.")]
    string CurrencyCode,
    [Required(ErrorMessage = "Indique si las anulaciones, cortesías y reintegros requieren aprobación.")]
    bool? RequiresReversalApproval,
    [Required(ErrorMessage = "La versión es obligatoria.")]
    [MaxLength(64, ErrorMessage = "La versión no es válida.")]
    string Version);

/// <summary>
/// Configuración del restaurante; <c>version</c> se envía al editarla. <c>timeZone</c> es el identificador
/// IANA de <c>Restaurant:TimeZone</c> y no se edita por la API.
/// </summary>
public sealed record SettingsResponse(
    string Name,
    string? Address,
    string? Phone,
    string? Email,
    string CurrencyCode,
    bool RequiresReversalApproval,
    string TimeZone,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    internal static SettingsResponse From(RestaurantSettings settings, string timeZone) => new(
        settings.Name,
        settings.Address,
        settings.Phone,
        settings.Email,
        settings.CurrencyCode,
        settings.RequiresReversalApproval,
        timeZone,
        settings.CreatedAt,
        settings.UpdatedAt,
        settings.Version.ToString(CultureInfo.InvariantCulture));
}
