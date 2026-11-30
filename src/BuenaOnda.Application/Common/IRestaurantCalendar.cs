namespace BuenaOnda.Application.Common;

/// <summary>
/// Fechas sin hora, evaluadas en la zona horaria del restaurante.
/// </summary>
public interface IRestaurantCalendar
{
    DateOnly Today { get; }

    /// <summary>Identificador IANA de la zona horaria.</summary>
    string TimeZone { get; }
}
