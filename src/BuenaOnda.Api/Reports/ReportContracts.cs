using BuenaOnda.Application.Reports;

namespace BuenaOnda.Api.Reports;

/// <summary>Reporte de ventas del período. Los importes en moneda del restaurante.</summary>
public sealed record SalesReportResponse(
    DateOnly From,
    DateOnly To,
    int Days,
    SalesReportTotals Totals,
    IReadOnlyList<TopProduct> TopProducts,
    IReadOnlyList<DailySales> DailySales,
    SalesBreakdowns Breakdowns,
    SalesComparison? Comparison,
    string? FromTime = null,
    string? ToTime = null)
{
    internal static SalesReportResponse Of(SalesReport report) => new(
        report.From, report.To, report.Days, report.Totals, report.TopProducts, report.DailySales,
        report.Breakdowns, report.Comparison, report.FromTime, report.ToTime);
}
