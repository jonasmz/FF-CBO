using BuenaOnda.Application.Reports;
using static BuenaOnda.Api.Reports.XlsxWriter;

namespace BuenaOnda.Api.Reports;

/// <summary>Distribución del reporte de ventas en hojas de Excel.</summary>
internal static class SalesReportSheets
{
    public static IReadOnlyList<Sheet> From(SalesReport report)
    {
        var t = report.Totals;
        IReadOnlyList<IReadOnlyList<object?>> summary =
        [
            ["Desde", report.From.ToString("yyyy-MM-dd")],
            ["Hasta", report.To.ToString("yyyy-MM-dd")],
            ["Días", report.Days],
            [],
            ["Concepto", "Cantidad", "Importe"],
            ["Ventas completadas", t.SalesCount, t.TotalAmount],
            ["Subtotal", null, t.SubtotalAmount],
            ["Descuentos", null, t.DiscountAmount],
            ["Devoluciones (anulaciones de producto)", t.VoidCount, t.VoidAmount],
            ["Cortesías", t.CourtesyCount, t.CourtesyAmount],
            ["Venta neta", null, t.NetSalesAmount],
            ["Reintegros", t.RefundCount, t.RefundAmount],
            ["Promedio por venta", null, t.AverageTicketAmount],
            ["Promedio por día", null, t.AverageDailyAmount],
        ];

        List<IReadOnlyList<object?>> products = [["Producto", "Cantidad", "Importe"]];
        products.AddRange(report.TopProducts.Select(p => (IReadOnlyList<object?>)[p.Name, p.Quantity, p.Amount]));

        List<IReadOnlyList<object?>> daily = [["Fecha", "Ventas", "Total"]];
        daily.AddRange(report.DailySales.Select(d =>
            (IReadOnlyList<object?>)[d.Date.ToString("yyyy-MM-dd"), d.SalesCount, d.TotalAmount]));

        return
        [
            new("Resumen", summary),
            new("Más vendidos", products),
            new("Por día", daily),
        ];
    }
}
