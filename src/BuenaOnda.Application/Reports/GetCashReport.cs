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
        var (start, end) = (range.Start, range.End);

        var sessions = await query.GetClosedSessionsAsync(start, end, cancellationToken);
        var movements = await query.GetManualMovementsAsync(start, end, cancellationToken);

        var shortage = -sessions.Where(s => s.DifferenceAmount < 0).Sum(s => s.DifferenceAmount);
        var surplus = sessions.Where(s => s.DifferenceAmount > 0).Sum(s => s.DifferenceAmount);

        return new CashReport(
            range.From, range.To, sessions.Count, shortage, surplus, surplus - shortage, sessions, movements,
            ReportRange.Format(range.FromTime), ReportRange.Format(range.ToTime));
    }
}
