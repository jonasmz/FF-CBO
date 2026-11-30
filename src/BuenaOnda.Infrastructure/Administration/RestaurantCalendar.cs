using BuenaOnda.Application.Common;
using Microsoft.Extensions.Options;

namespace BuenaOnda.Infrastructure.Administration;

internal sealed class RestaurantCalendar(TimeProvider timeProvider, IOptions<RestaurantOptions> options)
    : IRestaurantCalendar
{
    // La configuración también admite identificadores de Windows: se publica siempre el de IANA.
    public string TimeZone => TimeZoneInfo.TryConvertWindowsIdToIanaId(options.Value.TimeZone, out var ianaId)
        ? ianaId
        : options.Value.TimeZone;

    public DateOnly Today => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTime(
            timeProvider.GetUtcNow(),
            TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone)).DateTime);
}
