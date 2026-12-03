using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Reports;

/// <summary>
/// Reporte de ventas por rango de fechas, en días del restaurante y ambos extremos incluidos. Solo ADMIN.
/// </summary>
public sealed class GetSalesReport(
    ISalesReportQuery query,
    IRestaurantCalendar calendar,
    ICurrentUser currentUser)
{
    public const int MaxDays = 366;
    public const int TopProductsLimit = 10;

    public async Task<Result<SalesReport>> ExecuteAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.Role != Role.Admin)
        {
            return ReportErrors.AdminOnly;
        }

        if (from > to || to.DayNumber - from.DayNumber + 1 > MaxDays)
        {
            return ReportErrors.InvalidDateRange;
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById(calendar.TimeZone);
        var start = StartOfDay(from, zone);
        var end = StartOfDay(to.AddDays(1), zone);
        var days = to.DayNumber - from.DayNumber + 1;

        var raw = await query.GetTotalsAsync(start, end, cancellationToken);
        var net = raw.TotalAmount - raw.VoidAmount - raw.CourtesyAmount;
        var totals = new SalesReportTotals(
            raw.SalesCount,
            raw.SubtotalAmount,
            raw.DiscountAmount,
            raw.TotalAmount,
            raw.VoidCount,
            raw.VoidAmount,
            raw.CourtesyCount,
            raw.CourtesyAmount,
            raw.RefundCount,
            raw.RefundAmount,
            net,
            raw.SalesCount == 0 ? 0 : Round(net / raw.SalesCount),
            Round(net / days));

        return new SalesReport(
            from,
            to,
            days,
            totals,
            await query.GetTopProductsAsync(start, end, TopProductsLimit, cancellationToken),
            await query.GetDailySalesAsync(start, end, calendar.TimeZone, cancellationToken));
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static DateTimeOffset StartOfDay(DateOnly date, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);

        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }
}
