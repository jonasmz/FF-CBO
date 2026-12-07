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
        ReportRangeInput input,
        bool compare = false,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.Role != Role.Admin)
        {
            return ReportErrors.AdminOnly;
        }

        var created = ReportRange.Create(input, TimeZoneInfo.FindSystemTimeZoneById(calendar.TimeZone));

        if (created.IsFailure)
        {
            return created.Error;
        }

        var range = created.Value;
        var (start, end, days) = (range.Start, range.End, range.Days);
        var withTime = range.HasTime;

        var dailySales = await query.GetDailySalesAsync(start, end, calendar.TimeZone, cancellationToken);
        var totals = BuildTotals(await query.GetTotalsAsync(start, end, cancellationToken), days, ActiveDays(dailySales), withTime);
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
            var before = range.Previous();
            var previous = BuildTotals(
                await query.GetTotalsAsync(before.Start, before.End, cancellationToken),
                before.Days,
                ActiveDays(await query.GetDailySalesAsync(before.Start, before.End, calendar.TimeZone, cancellationToken)),
                withTime);
            comparison = new SalesComparison(
                before.From, before.To, Indicators(totals, previous),
                ReportRange.Format(before.FromTime), ReportRange.Format(before.ToTime));
        }

        return new SalesReport(
            range.From,
            range.To,
            days,
            totals,
            await query.GetTopProductsAsync(start, end, TopProductsLimit, cancellationToken),
            dailySales,
            breakdowns,
            comparison,
            ReportRange.Format(range.FromTime),
            ReportRange.Format(range.ToTime));
    }

    private static int ActiveDays(IReadOnlyList<DailySales> daily) => daily.Count(d => d.SalesCount > 0);

    private static SalesReportTotals BuildTotals(SalesReportRaw raw, int days, int activeDays, bool withTime)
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
            withTime ? null : Round(net / days),
            activeDays,
            withTime ? null : activeDays == 0 ? 0 : Round(net / activeDays));
    }

    private static List<SalesIndicator> Indicators(SalesReportTotals current, SalesReportTotals previous)
    {
        List<SalesIndicator> indicators =
        [
            Indicator("salesCount", true, current.SalesCount, previous.SalesCount),
            Indicator("totalAmount", true, current.TotalAmount, previous.TotalAmount),
            Indicator("netSalesAmount", true, current.NetSalesAmount, previous.NetSalesAmount),
            Indicator("averageTicketAmount", true, current.AverageTicketAmount, previous.AverageTicketAmount),
            Indicator("voidAmount", false, current.VoidAmount, previous.VoidAmount),
            Indicator("courtesyAmount", false, current.CourtesyAmount, previous.CourtesyAmount),
            Indicator("refundAmount", false, current.RefundAmount, previous.RefundAmount),
        ];

        // Con horas los promedios diarios no existen y no tienen tendencia (RN-11-30); el orden sin horas no cambia.
        if (current.AverageDailyAmount is { } daily && previous.AverageDailyAmount is { } previousDaily
            && current.AverageActiveDayAmount is { } active && previous.AverageActiveDayAmount is { } previousActive)
        {
            indicators.Insert(4, Indicator("averageDailyAmount", true, daily, previousDaily));
            indicators.Insert(5, Indicator("averageActiveDayAmount", true, active, previousActive));
        }

        return indicators;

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
}
