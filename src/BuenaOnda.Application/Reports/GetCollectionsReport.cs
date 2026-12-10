using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Reports;

namespace BuenaOnda.Application.Reports;

/// <summary>
/// Reporte de cobros del período y deuda abierta de hoy (RN-11-09 a RN-11-12). Solo ADMIN.
/// </summary>
public sealed class GetCollectionsReport(
    ICollectionsQuery query,
    IRestaurantCalendar calendar,
    ICurrentUser currentUser)
{
    private static readonly (string Key, string Label, AgingBucket Bucket)[] Buckets =
    [
        ("0-7", "0 a 7 días", AgingBucket.Days0To7),
        ("8-30", "8 a 30 días", AgingBucket.Days8To30),
        ("31-60", "31 a 60 días", AgingBucket.Days31To60),
        ("60+", "Más de 60 días", AgingBucket.Over60),
    ];

    public async Task<Result<CollectionsReport>> ExecuteAsync(
        ReportRangeInput input,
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

        var cells = await query.GetCollectionCellsAsync(start, end, calendar.TimeZone, cancellationToken);
        var debtCells = await query.GetOpenDebtAsync(calendar.Today, calendar.TimeZone, cancellationToken);
        var period = await query.GetPeriodDebtAsync(start, end, cancellationToken);

        var paid = cells.Sum(c => c.Paid);
        var refunded = cells.Sum(c => c.Refunded);

        var byMethod = cells
            .GroupBy(c => (c.PaymentMethodId, c.PaymentMethodName))
            .Select(g => new CollectedByMethod(
                g.Key.PaymentMethodId, g.Key.PaymentMethodName,
                g.Sum(c => c.Paid), g.Sum(c => c.Refunded), g.Sum(c => c.Paid - c.Refunded)))
            .OrderByDescending(m => m.NetAmount)
            .ThenBy(m => m.Name)
            .ToList();

        // Todos los días del rango (los de los extremos pueden ser parciales), con ceros donde no hubo movimiento.
        var byDay = Enumerable.Range(0, days)
            .Select(i =>
            {
                var date = range.FirstDay.AddDays(i);
                var day = cells.Where(c => c.Date == date).ToList();
                var dayPaid = day.Sum(c => c.Paid);
                var dayRefunded = day.Sum(c => c.Refunded);

                return new CollectedByDay(date, dayPaid, dayRefunded, dayPaid - dayRefunded);
            })
            .ToList();

        var byAge = Buckets
            .Select(b =>
            {
                var rows = debtCells.Where(c => AgingBuckets.For(c.AgeDays) == b.Bucket).ToList();

                return new DebtByAge(b.Key, b.Label, rows.Sum(c => c.DebtCount), rows.Sum(c => c.Amount));
            })
            .ToList();

        var byEmployee = debtCells
            .GroupBy(c => c.EmployeeId is { } id ? (id.ToString(), c.EmployeeName ?? "") : ("none", "Sin empleado"))
            .Select(g => new DebtByEmployee(g.Key.Item1, g.Key.Item2, g.Sum(c => c.DebtCount), g.Sum(c => c.Amount)))
            .OrderByDescending(e => e.Amount)
            .ThenBy(e => e.Label)
            .ToList();

        decimal? rate = period.PeriodNetSales == 0
            ? null
            : Math.Round(period.CollectedFromPeriodSales / period.PeriodNetSales, 4, MidpointRounding.AwayFromZero);

        return new CollectionsReport(
            range.From,
            range.To,
            days,
            new CollectedTotals(paid, refunded, paid - refunded),
            byMethod,
            byDay,
            new DebtSummary(
                calendar.Today,
                debtCells.Sum(c => c.DebtCount),
                debtCells.Sum(c => c.Amount),
                byAge,
                byEmployee,
                period.GeneratedCount,
                period.GeneratedAmount,
                period.DebtCollectedAmount,
                period.CollectedFromPeriodSales,
                period.PeriodNetSales,
                rate),
            ReportRange.Format(range.FromTime),
            ReportRange.Format(range.ToTime));
    }
}
