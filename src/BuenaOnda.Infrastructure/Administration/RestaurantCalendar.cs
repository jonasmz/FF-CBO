using BuenaOnda.Application.Common;
using Microsoft.Extensions.Options;

namespace BuenaOnda.Infrastructure.Administration;

internal sealed class RestaurantCalendar(TimeProvider timeProvider, IOptions<RestaurantOptions> options)
    : IRestaurantCalendar
{
    public DateOnly Today => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTime(
            timeProvider.GetUtcNow(),
            TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone)).DateTime);
}
