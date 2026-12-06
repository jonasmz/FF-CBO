using BuenaOnda.Api.Reports.Rendering;
using BuenaOnda.Application.Reports;

namespace BuenaOnda.Api.Reports;

/// <summary>Distribución del reporte de ventas en hojas de Excel.</summary>
internal static class SalesReportSheets
{
    public static byte[] Build(SalesReport report)
    {
        var book = new ExcelBook();
        var t = report.Totals;

        var summary = book.AddSheet("Resumen", landscape: false);
        summary.Title("Reporte de ventas");
        summary.Label("Desde", report.From.ToDateTime(TimeOnly.MinValue), ColumnKind.Date);
        summary.Label("Hasta", report.To.ToDateTime(TimeOnly.MinValue), ColumnKind.Date);
        summary.Label("Días", report.Days, ColumnKind.Integer);
        summary.Skip();
        summary.Table("Indicadores", [new("Concepto"), new("Cantidad", ColumnKind.Integer), new("Importe", ColumnKind.Money)],
        [
            ["Ventas completadas", t.SalesCount, t.TotalAmount],
            ["Subtotal", null, t.SubtotalAmount],
            ["Descuentos", null, t.DiscountAmount],
            ["Devoluciones (anulaciones de producto)", t.VoidCount, t.VoidAmount],
            ["Cortesías", t.CourtesyCount, t.CourtesyAmount],
            ["Venta neta", null, t.NetSalesAmount],
            ["Reintegros", t.RefundCount, t.RefundAmount],
            ["Promedio por venta", null, t.AverageTicketAmount],
            ["Promedio por día del período", report.Days, t.AverageDailyAmount],
            ["Promedio por día con ventas", t.ActiveDays, t.AverageActiveDayAmount],
        ]);

        var products = book.AddSheet("Más vendidos");
        products.Table("MasVendidos", [new("Producto"), new("Cantidad", ColumnKind.Integer, true), new("Importe", ColumnKind.Money, true)],
            [.. report.TopProducts.Select(p => (IReadOnlyList<object?>)[p.Name, p.Quantity, p.Amount])], freezeHeader: true);

        var daily = book.AddSheet("Por día");
        var table = daily.Table("PorDia", [new("Fecha", ColumnKind.Date), new("Ventas", ColumnKind.Integer, true), new("Total", ColumnKind.Money, true)],
            [.. report.DailySales.Select(d => (IReadOnlyList<object?>)[d.Date.ToDateTime(TimeOnly.MinValue), d.SalesCount, d.TotalAmount])], freezeHeader: true);
        daily.Chart(ChartKind.Bars, "Total por día", table, 0, [2], 4, 2);

        return book.Build();
    }
}
