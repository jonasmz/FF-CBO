using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Reports;

/// <summary>
/// Ventas con el detalle de sus cobros (RN-11-13 a RN-11-15). Entran las completadas en el período y las que
/// recibieron un cobro en él. Solo ADMIN.
/// </summary>
public sealed class GetSalesPaymentsReport(
    ISalesPaymentsQuery query,
    IRestaurantCalendar calendar,
    ICurrentUser currentUser)
{
    private static readonly string[] Statuses = ["OPEN", "COMPLETED", "CANCELLED"];

    public async Task<Result<Page<SalePaymentsEntry>>> ExecuteAsync(
        DateOnly from,
        DateOnly to,
        SalesPaymentsFilter filter,
        PageRequest page,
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

        if (filter.Status is not null)
        {
            filter = filter with { Status = filter.Status.ToUpperInvariant() };

            if (!Statuses.Contains(filter.Status))
            {
                return ReportErrors.InvalidStatus;
            }
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById(calendar.TimeZone);
        var start = StartOfDay(from, zone);
        var end = StartOfDay(to.AddDays(1), zone);

        var sales = await query.ListSalesAsync(start, end, filter, page, cancellationToken);
        var payments = (await query.GetPaymentsAsync([.. sales.Items.Select(s => s.Id)], cancellationToken))
            .ToLookup(p => p.SaleId);

        var entries = sales.Items.Select(s =>
        {
            var balance = s.TotalAmount - s.AdjustedAmount - s.PaidAmount;

            return new SalePaymentsEntry(
                s.Id, s.Id, s.Date, s.SaleType, s.TableNumber, s.EmployeeId, s.EmployeeName, s.Status,
                s.TotalAmount, s.AdjustedAmount, s.PaidAmount, s.RefundedAmount, balance,
                s.Status == "COMPLETED" && balance > 0,
                [.. payments[s.Id].OrderBy(p => p.PaidAt).ThenBy(p => p.Id).Select(p => new SalePaymentLine(
                    p.Id, p.PaidAt, p.PaymentMethodId, p.PaymentMethodName, p.Amount, p.Reference,
                    p.UserId, p.UserName, p.CashRegisterSessionId))]);
        });

        return new Page<SalePaymentsEntry>([.. entries], sales.Total);
    }

    private static DateTimeOffset StartOfDay(DateOnly date, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);

        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }
}
