namespace BuenaOnda.Infrastructure.Administration;

/// <summary>
/// Claves de la sección <c>Restaurant</c>.
/// </summary>
internal sealed class RestaurantOptions
{
    public const string SectionName = "Restaurant";

    public string TimeZone { get; set; } = "America/Argentina/Buenos_Aires";

    public bool HasValidTimeZone() => TimeZoneInfo.TryFindSystemTimeZoneById(TimeZone, out _);
}
