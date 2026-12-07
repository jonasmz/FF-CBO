using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Reports;

/// <summary>Caja del período (RN-11-16). Solo ADMIN.</summary>
public sealed class GetCashReport(
    ICashReportQuery query,
    IRestaurantCalendar calendar,
    ICurrentUser currentUser)
{
    public async Task<Result<CashReport>> ExecuteAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.Role != Role.Admin)
        {
            return ReportErrors.AdminOnly;
        }

        if (from > to || to.DayNumber - from.DayNumber + 1 > GetSalesReport.MaxDays)
        {
            return ReportErrors.InvalidDateRange;
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById(calendar.TimeZone);
        var start = ReportPeriod.StartOfDay(from, zone);
        var end = ReportPeriod.StartOfDay(to.AddDays(1), zone);

        var sessions = await query.GetClosedSessionsAsync(start, end, cancellationToken);
        var movements = await query.GetManualMovementsAsync(start, end, cancellationToken);

        var shortage = -sessions.Where(s => s.DifferenceAmount < 0).Sum(s => s.DifferenceAmount);
        var surplus = sessions.Where(s => s.DifferenceAmount > 0).Sum(s => s.DifferenceAmount);

        return new CashReport(from, to, sessions.Count, shortage, surplus, surplus - shortage, sessions, movements);
    }
}
