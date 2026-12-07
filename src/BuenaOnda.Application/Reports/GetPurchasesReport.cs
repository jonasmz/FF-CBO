using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Reports;

/// <summary>Compras recibidas en el período y margen teórico (RN-11-17 y RN-11-18). Solo ADMIN.</summary>
public sealed class GetPurchasesReport(
    IPurchasesReportQuery query,
    IRestaurantCalendar calendar,
    ICurrentUser currentUser)
{
    public async Task<Result<PurchasesReport>> ExecuteAsync(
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

        var suppliers = await query.GetBySupplierAsync(start, end, cancellationToken);
        var ingredients = await query.GetByIngredientAsync(start, end, cancellationToken);
        var costs = await query.GetProductCostsAsync(cancellationToken);

        var margins = costs
            .Select(c => c.CostAmount is { } cost
                ? new ProductMargin(
                    c.MenuItemId, c.Name, c.Price, cost, c.Price - cost,
                    c.Price == 0 ? null : Math.Round((c.Price - cost) / c.Price * 100, 1))
                : new ProductMargin(c.MenuItemId, c.Name, c.Price, null, null, null))
            .OrderByDescending(m => m.MarginPercent.HasValue)
            .ThenByDescending(m => m.MarginPercent)
            .ThenBy(m => m.Name)
            .ToList();

        return new PurchasesReport(
            from, to, suppliers.Sum(s => s.OrderCount), suppliers.Sum(s => s.Amount), suppliers, ingredients, margins);
    }
}
