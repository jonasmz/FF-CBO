using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Reports;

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

    private static readonly string[] WeekdayNames =
        ["Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo"];

    public async Task<Result<SalesReport>> ExecuteAsync(
        DateOnly from,
        DateOnly to,
        bool compare = false,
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

        var dailySales = await query.GetDailySalesAsync(start, end, calendar.TimeZone, cancellationToken);
        var totals = BuildTotals(await query.GetTotalsAsync(start, end, cancellationToken), days, ActiveDays(dailySales));
        var cells = await query.GetNetSalesCellsAsync(start, end, calendar.TimeZone, cancellationToken);
        var breakdowns = new SalesBreakdowns(
            Group(cells, c => (c.SaleType, c.SaleType == "TABLE" ? "Mesa" : "Directa")),
            Group(cells, c => c.EmployeeId is { } id
                ? (id.ToString(), c.EmployeeName ?? "")
                : ("none", "Sin empleado")),
            Group(cells, c => c.PaymentMethodId is { } id
                ? (id.ToString(), c.PaymentMethodName ?? "")
                : ("none", "Sin cobro")),
            Fill(Group(cells, c => (c.Hour.ToString(), $"{c.Hour:00}:00")), 24, i => (i.ToString(), $"{i:00}:00")),
            Fill(
                Group(cells, c => (c.IsoWeekday.ToString(), WeekdayNames[c.IsoWeekday - 1])),
                7,
                i => ((i + 1).ToString(), WeekdayNames[i])),
            await query.GetCategorySalesAsync(start, end, cancellationToken));

        SalesComparison? comparison = null;
        if (compare)
        {
            var previousFrom = from.AddDays(-days);
            var previousTo = from.AddDays(-1);
            var previousStart = StartOfDay(previousFrom, zone);
            var previous = BuildTotals(
                await query.GetTotalsAsync(previousStart, start, cancellationToken),
                days,
                ActiveDays(await query.GetDailySalesAsync(previousStart, start, calendar.TimeZone, cancellationToken)));
            comparison = new SalesComparison(previousFrom, previousTo, Indicators(totals, previous));
        }

        return new SalesReport(
            from,
            to,
            days,
            totals,
            await query.GetTopProductsAsync(start, end, TopProductsLimit, cancellationToken),
            dailySales,
            breakdowns,
            comparison);
    }

    private static int ActiveDays(IReadOnlyList<DailySales> daily) => daily.Count(d => d.SalesCount > 0);

    private static SalesReportTotals BuildTotals(SalesReportRaw raw, int days, int activeDays)
    {
        var net = raw.TotalAmount - raw.VoidAmount - raw.CourtesyAmount;

        return new SalesReportTotals(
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
            Round(net / days),
            activeDays,
            activeDays == 0 ? 0 : Round(net / activeDays));
    }

    private static List<SalesIndicator> Indicators(SalesReportTotals current, SalesReportTotals previous)
    {
        return
        [
            Indicator("salesCount", true, current.SalesCount, previous.SalesCount),
            Indicator("totalAmount", true, current.TotalAmount, previous.TotalAmount),
            Indicator("netSalesAmount", true, current.NetSalesAmount, previous.NetSalesAmount),
            Indicator("averageTicketAmount", true, current.AverageTicketAmount, previous.AverageTicketAmount),
            Indicator("averageDailyAmount", true, current.AverageDailyAmount, previous.AverageDailyAmount),
            Indicator("averageActiveDayAmount", true, current.AverageActiveDayAmount, previous.AverageActiveDayAmount),
            Indicator("voidAmount", false, current.VoidAmount, previous.VoidAmount),
            Indicator("courtesyAmount", false, current.CourtesyAmount, previous.CourtesyAmount),
            Indicator("refundAmount", false, current.RefundAmount, previous.RefundAmount),
        ];

        static SalesIndicator Indicator(string key, bool higherIsBetter, decimal current, decimal previous)
        {
            var variation = new Variation(current, previous);

            return new SalesIndicator(key, higherIsBetter, current, previous, variation.Delta, variation.DeltaPercent);
        }
    }

    private static List<BreakdownLine> Group(
        IReadOnlyList<NetSalesCell> cells,
        Func<NetSalesCell, (string Key, string Label)> select) =>
        [.. cells
            .GroupBy(select)
            .Select(g => new BreakdownLine(g.Key.Key, g.Key.Label, g.Sum(c => c.SalesCount), g.Sum(c => c.NetAmount)))
            .OrderByDescending(line => line.NetAmount)
            .ThenBy(line => line.Label)];

    /// <summary>Hora y día de la semana salen completos y en orden, con ceros donde no hubo ventas.</summary>
    private static List<BreakdownLine> Fill(
        List<BreakdownLine> lines,
        int count,
        Func<int, (string Key, string Label)> slot)
    {
        var byKey = lines.ToDictionary(line => line.Key);

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var (key, label) = slot(i);

            return byKey.TryGetValue(key, out var line) ? line : new BreakdownLine(key, label, 0, 0);
        })];
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static DateTimeOffset StartOfDay(DateOnly date, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);

        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }
}
