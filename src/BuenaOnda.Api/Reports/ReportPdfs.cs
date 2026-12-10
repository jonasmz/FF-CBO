using System.Globalization;
using BuenaOnda.Api.Reports.Rendering;
using BuenaOnda.Application.Reports;

namespace BuenaOnda.Api.Reports;

/// <summary>Distribución de los informes exportables en PDF A4 (RN-11-19 a RN-11-22): mismos datos que el Excel.</summary>
internal static class ReportPdfs
{
    private static readonly NumberFormatInfo Es = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = ".", NumberGroupSizes = [3] };

    private static readonly Dictionary<string, string> IndicatorLabels = new()
    {
        ["salesCount"] = "Ventas completadas",
        ["totalAmount"] = "Total vendido",
        ["netSalesAmount"] = "Venta neta",
        ["averageTicketAmount"] = "Promedio por venta",
        ["averageDailyAmount"] = "Promedio por día del período",
        ["averageActiveDayAmount"] = "Promedio por día con ventas",
        ["voidAmount"] = "Anulaciones de producto",
        ["courtesyAmount"] = "Cortesías",
        ["refundAmount"] = "Reintegros",
    };

    private static readonly Dictionary<string, string> Statuses = new()
    {
        ["OPEN"] = "Abierta",
        ["COMPLETED"] = "Completada",
        ["CANCELLED"] = "Cancelada",
    };

    private static readonly PdfColumn[] PaymentColumns =
    [
        new("Venta", 1), new("Fecha", 2), new("Tipo", 1.2f), new("Empleado", 2), new("Estado", 1.4f),
        new("Total", 1.4f, true), new("Ajustes", 1.2f, true), new("Cobrado", 1.4f, true), new("Reintegrado", 1.4f, true), new("Saldo", 1.4f, true),
    ];

    private static string M(decimal value) => value.ToString("#,##0.00", Es);

    private static string MN(decimal? value) => value is null ? "—" : M(value.Value);

    private static string N(decimal value) => value.ToString("#,##0.##", Es);

    private static string Pct(decimal? value) => value is null ? "—" : value.Value.ToString("0.0", Es) + " %";

    private static string Period(DateOnly from, string? fromTime, DateOnly to, string? toTime) =>
        $"Período {ReportLabels.Range(from, fromTime, to, toTime)}";

    private static string Local(DateTimeOffset value, string timeZone) =>
        TimeZoneInfo.ConvertTime(value, TimeZoneInfo.FindSystemTimeZoneById(timeZone)).ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>Fecha sin hora como <c>dd/MM/yyyy</c>, el formato de la interfaz (es-AR).</summary>
    internal static string D(DateOnly value) => value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    private static string[] Row(params string[] values) => values;

    public static byte[] Overview(OverviewExport data, string restaurant, string generatedBy)
    {
        var sales = data.Sales;
        var doc = new PdfDoc(restaurant, "Informe integral", Period(sales.From, sales.FromTime, sales.To, sales.ToTime), generatedBy);
        var totals = sales.Totals;

        doc.Heading("Resumen");
        doc.Indicators([
            ("Venta neta", M(totals.NetSalesAmount), null),
            ("Ventas completadas", N(totals.SalesCount), null),
            ("Promedio por venta", M(totals.AverageTicketAmount), null),
            ("Cobrado neto", M(data.Collections.Collected.NetAmount), null),
        ]);

        if (sales.Comparison is { } comparison)
        {
            doc.Heading($"Tendencia frente a {ReportLabels.Range(comparison.PreviousFrom, comparison.PreviousFromTime, comparison.PreviousTo, comparison.PreviousToTime)}");
            doc.Table(
                [new("Indicador", 3), new("Actual", 2, true), new("Anterior", 2, true), new("Variación", 2, true), new("Variación %", 1.5f, true)],
                [.. comparison.Indicators.Select(i => (IReadOnlyList<string>)Row(
                    IndicatorLabels.GetValueOrDefault(i.Key, i.Key), M(i.Current), M(i.Previous), M(i.Delta), Pct(i.DeltaPercent)))]);
        }

        var debt = data.Collections.Debt;
        doc.Table(
            [new("Cobros y deuda", 4), new("Valor", 2, true)],
            [
                Row("Cobrado en el período (neto)", M(data.Collections.Collected.NetAmount)),
                Row("Deuda abierta hoy", M(debt.OpenAmount)),
                Row("Deuda generada en el período", M(debt.GeneratedAmount)),
                Row("Cobro de deuda anterior", M(debt.DebtCollectedAmount)),
                Row("Tasa de cobro", Pct(debt.CollectionRate * 100)),
                Row("Compras recibidas", M(data.Purchases.TotalAmount)),
                Row("Diferencia neta de caja", M(data.Cash.NetDifferenceAmount)),
            ]);

        doc.Heading("Ventas");
        doc.Chart(ChartKind.Line, "Total vendido por día", "Total vendido ($)", "día del período (dd/MM)", "importe vendido en pesos", [.. sales.DailySales.Select(d => d.Date.ToString("dd/MM", CultureInfo.InvariantCulture))], [.. sales.DailySales.Select(d => d.TotalAmount)]);
        doc.Chart(ChartKind.Bars, "Venta neta por hora", "Venta neta ($)", "hora del día", "venta neta en pesos", [.. sales.Breakdowns.ByHour.Select(l => l.Label)], [.. sales.Breakdowns.ByHour.Select(l => l.NetAmount)]);
        Breakdown(doc, "Día de la semana", sales.Breakdowns.ByWeekday);
        Breakdown(doc, "Tipo de venta", sales.Breakdowns.BySaleType);
        Breakdown(doc, "Empleado", sales.Breakdowns.ByEmployee);
        Breakdown(doc, "Medio de pago principal", [.. sales.Breakdowns.ByPaymentMethod.Where(l => l.NetAmount != 0)]);
        doc.Table(
            [new("Categoría", 3), new("Cantidad", 1.5f, true), new("Importe", 2, true)],
            [.. sales.Breakdowns.ByCategory.Select(c => (IReadOnlyList<string>)Row(c.Name, N(c.Quantity), M(c.Amount)))]);
        doc.Table(
            [new("Producto más vendido", 3), new("Cantidad", 1.5f, true), new("Importe", 2, true)],
            [.. sales.TopProducts.Select(p => (IReadOnlyList<string>)Row(p.Name, N(p.Quantity), M(p.Amount)))]);

        doc.Heading("Cobros y deudas");
        doc.Chart(ChartKind.Bars, "Cobrado por medio de pago (neto)", "Cobrado neto ($)", "medio de pago", "cobrado menos devuelto, en pesos",
            [.. data.Collections.ByPaymentMethod.Select(m => m.Name)], [.. data.Collections.ByPaymentMethod.Select(m => m.NetAmount)]);
        doc.Table(
            [new("Medio de pago", 3), new("Cobrado", 2, true), new("Devuelto", 2, true), new("Neto", 2, true)],
            [.. data.Collections.ByPaymentMethod.Select(m => (IReadOnlyList<string>)Row(m.Name, M(m.PaidAmount), M(m.RefundedAmount), M(m.NetAmount)))]);
        Aging(doc, debt);

        doc.Heading("Caja");
        doc.Table(
            [new("Sesiones cerradas", 2), new("Faltantes", 2, true), new("Sobrantes", 2, true), new("Diferencia neta", 2, true)],
            [Row(N(data.Cash.SessionCount), M(data.Cash.ShortageAmount), M(data.Cash.SurplusAmount), M(data.Cash.NetDifferenceAmount))]);
        doc.Table(
            [new("Sesión", 1), new("Apertura", 2), new("Cierre", 2), new("Esperado", 1.6f, true), new("Contado", 1.6f, true), new("Diferencia", 1.6f, true)],
            [.. data.Cash.Sessions.Select(s => (IReadOnlyList<string>)Row(
                s.Id.ToString(CultureInfo.InvariantCulture), Local(s.OpenedAt, data.TimeZone), Local(s.ClosedAt, data.TimeZone),
                M(s.ExpectedClosingAmount), M(s.CountedClosingAmount), M(s.DifferenceAmount)))]);
        doc.Table(
            [new("Usuario", 3), new("Entradas", 1.2f, true), new("Importe", 1.8f, true), new("Salidas", 1.2f, true), new("Importe", 1.8f, true)],
            [.. data.Cash.ManualMovements.Select(m => (IReadOnlyList<string>)Row(
                m.UserName, N(m.CashInCount), M(m.CashInAmount), N(m.CashOutCount), M(m.CashOutAmount)))]);

        doc.Heading("Compras");
        doc.Table(
            [new("Proveedor", 3), new("Órdenes", 1.2f, true), new("Importe", 2, true)],
            [.. data.Purchases.Suppliers.Select(s => (IReadOnlyList<string>)Row(s.Name, N(s.OrderCount), M(s.Amount)))],
            [$"Total ({N(data.Purchases.OrderCount)} órdenes)", "", M(data.Purchases.TotalAmount)]);
        doc.Table(
            [new("Ingrediente", 3), new("Unidad", 1), new("Cantidad", 1.5f, true), new("Importe", 2, true)],
            [.. data.Purchases.Ingredients.Select(i => (IReadOnlyList<string>)Row(i.Name, i.BaseUnit, N(i.Quantity), M(i.Amount)))]);
        doc.Table(
            [new("Margen teórico por producto", 3), new("Precio", 1.6f, true), new("Costo", 1.6f, true), new("Margen", 1.6f, true), new("Margen %", 1.3f, true)],
            [.. data.Purchases.Margins.Select(m => (IReadOnlyList<string>)Row(m.Name, M(m.Price), MN(m.CostAmount), MN(m.MarginAmount), Pct(m.MarginPercent)))]);

        return doc.Build();
    }

    /// <summary>El informe de ventas y cobros va apaisado, con cada venta y sus cobros sin partirse (RN-11-14).</summary>
    public static byte[] SalesPayments(SalesPaymentsExport data, string restaurant, string generatedBy)
    {
        var filters = $"Estado: {(data.Filter.Status is { } s ? Statuses.GetValueOrDefault(s, s) : "todos")} · Solo con deuda: {(data.Filter.WithDebt ? "sí" : "no")}";
        var doc = new PdfDoc(restaurant, "Informe de ventas y cobros", $"{Period(data.From, data.FromTime, data.To, data.ToTime)} · {filters}", generatedBy, landscape: true);

        SalesPaymentsBody(doc, data.Sales, data.TimeZone);

        return doc.Build();
    }

    /// <summary>Página 1: totales, cobros, anulaciones, cortesías, reintegros y deuda. Desde la 2: ventas con productos y cobros, y productos vendidos.</summary>
    public static byte[] SalesSummary(SalesSummaryExport data, string restaurant, string generatedBy)
    {
        var sales = data.Sales;
        var totals = sales.Totals;
        var collected = data.Collections.Collected;
        var debt = data.Collections.Debt;
        var doc = new PdfDoc(restaurant, "Resumen de ventas", Period(sales.From, sales.FromTime, sales.To, sales.ToTime), generatedBy);

        doc.Heading("Ventas");
        doc.Indicators([
            ("Venta total", M(totals.TotalAmount), null),
            ("Venta neta", M(totals.NetSalesAmount), null),
            ("Ventas completadas", N(totals.SalesCount), null),
            ("Promedio por venta", M(totals.AverageTicketAmount), null),
            ("Cobrado neto", M(collected.NetAmount), null),
        ]);

        doc.Heading("Cobros");
        doc.Table(
            [new("Medio de cobro", 3), new("Cobrado", 2, true), new("Devuelto", 2, true), new("Neto", 2, true)],
            [.. data.Collections.ByPaymentMethod.Select(m => (IReadOnlyList<string>)Row(m.Name, M(m.PaidAmount), M(m.RefundedAmount), M(m.NetAmount)))],
            ["Total cobrado", M(collected.PaidAmount), M(collected.RefundedAmount), M(collected.NetAmount)]);

        doc.Heading("Anulaciones, cortesías, reintegros y deuda");
        doc.Table(
            [new("Concepto", 4), new("Cantidad", 1.5f, true), new("Importe", 2, true)],
            [
                Row("Anulaciones de producto", N(totals.VoidCount), M(totals.VoidAmount)),
                Row("Cortesías", N(totals.CourtesyCount), M(totals.CourtesyAmount)),
                Row("Reintegros", N(totals.RefundCount), M(totals.RefundAmount)),
                Row($"Deuda abierta hoy ({D(debt.AsOf)})", N(debt.OpenCount), M(debt.OpenAmount)),
                Row("Deuda generada en el período", N(debt.GeneratedCount), M(debt.GeneratedAmount)),
            ]);

        doc.PageBreak();
        doc.Heading("Detalle de ventas");
        doc.GroupedTable(
            [new("Venta", 1), new("Fecha", 2.2f), new("Tipo", 1.3f), new("Empleado", 2), new("Total", 1.5f, true), new("Cobrado", 1.5f, true), new("Saldo", 1.5f, true)],
            data.Details.Select(d => (
                (IReadOnlyList<string>)Row(
                    d.Sale.Id.ToString(CultureInfo.InvariantCulture), Local(d.Sale.Date, data.TimeZone),
                    d.Sale.SaleType == "TABLE" ? $"Mesa {d.Sale.TableNumber}" : "Directa", d.Sale.EmployeeName ?? "Sin empleado",
                    M(d.Sale.TotalAmount), M(d.Sale.PaidAmount), M(d.Sale.BalanceAmount)),
                (IReadOnlyList<string>)[
                    .. d.Items.Select(i => $"Producto: {N(i.Quantity)} × {i.Name} · {M(i.UnitPrice)} c/u · {M(i.Amount)}"),
                    .. d.Sale.Payments.Count == 0
                        ? new[] { "Sin cobros" }
                        : d.Sale.Payments.Select(p => $"Cobro: {p.PaymentMethodName} · {M(p.Amount)} · {Local(p.PaidAt, data.TimeZone)}"),
                ],
                d.Sale.HasDebt)));

        doc.Heading("Productos vendidos");
        doc.Table(
            [new("Producto", 4), new("Cantidad", 1.5f, true), new("Total vendido", 2, true)],
            [.. data.Products.Select(p => (IReadOnlyList<string>)Row(p.Name, N(p.Quantity), M(p.Amount)))],
            ["Total", "", M(data.Products.Sum(p => p.Amount))]);

        return doc.Build();
    }

    public static byte[] Debts(DebtsExport data, string restaurant, string generatedBy)
    {
        var debt = data.Debt;
        var doc = new PdfDoc(restaurant, "Deudas abiertas", $"Al día {D(debt.AsOf)}", generatedBy, landscape: true);

        doc.Indicators([("Ventas con saldo", N(debt.OpenCount), null), ("Deuda total", M(debt.OpenAmount), null)]);
        Aging(doc, debt);
        doc.Heading("Ventas con saldo");
        SalesPaymentsBody(doc, data.Sales, data.TimeZone);

        return doc.Build();
    }

    private static void Breakdown(PdfDoc doc, string header, IReadOnlyList<BreakdownLine> lines) =>
        doc.Table(
            [new(header, 3), new("Ventas", 1.2f, true), new("Venta neta", 2, true)],
            [.. lines.Select(l => (IReadOnlyList<string>)Row(l.Label, N(l.SalesCount), M(l.NetAmount)))]);

    private static void Aging(PdfDoc doc, DebtSummary debt)
    {
        doc.Table(
            [new("Antigüedad de la deuda", 3), new("Ventas", 1.2f, true), new("Saldo", 2, true)],
            [.. debt.ByAge.Select(a => (IReadOnlyList<string>)Row(a.Label, N(a.Count), M(a.Amount)))]);
        doc.Table(
            [new("Deuda por empleado", 3), new("Ventas", 1.2f, true), new("Saldo", 2, true)],
            [.. debt.ByEmployee.Select(e => (IReadOnlyList<string>)Row(e.Label, N(e.Count), M(e.Amount)))]);
    }

    private static void SalesPaymentsBody(PdfDoc doc, IReadOnlyList<SalePaymentsEntry> sales, string timeZone) =>
        doc.GroupedTable(PaymentColumns, sales.Select(sale => (
            (IReadOnlyList<string>)Row(
                sale.Id.ToString(CultureInfo.InvariantCulture), Local(sale.Date, timeZone),
                sale.SaleType == "TABLE" ? $"Mesa {sale.TableNumber}" : "Directa",
                sale.EmployeeName ?? "Sin empleado", Statuses.GetValueOrDefault(sale.Status, sale.Status),
                M(sale.TotalAmount), M(sale.AdjustedAmount), M(sale.PaidAmount), M(sale.RefundedAmount), M(sale.BalanceAmount)),
            (IReadOnlyList<string>)(sale.Payments.Count == 0
                ? ["Sin cobros"]
                : [.. sale.Payments.Select(p =>
                    $"Cobro {p.Id} · {Local(p.PaidAt, timeZone)} · {p.PaymentMethodName} · {M(p.Amount)}"
                    + (string.IsNullOrWhiteSpace(p.Reference) ? "" : $" · ref. {p.Reference}")
                    + $" · {p.UserName} · caja {p.CashRegisterSessionId}")]),
            sale.HasDebt)));
}
