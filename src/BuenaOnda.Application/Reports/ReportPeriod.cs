namespace BuenaOnda.Application.Reports;

internal static class ReportPeriod
{
    /// <summary>Inicio del día del restaurante como instante UTC.</summary>
    public static DateTimeOffset StartOfDay(DateOnly date, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);

        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }
}
