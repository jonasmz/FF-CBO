using BuenaOnda.Api.Reports.Rendering;
using BuenaOnda.Application.Reports;

namespace BuenaOnda.Api.Reports;

/// <summary>Distribución de los informes exportables en hojas de Excel (RN-11-19 a RN-11-22).</summary>
internal static class ReportWorkbooks
{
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

    private static IReadOnlyList<object?> Row(params object?[] values) => values;

    private static DateTime Local(DateTimeOffset value, string timeZone) =>
        TimeZoneInfo.ConvertTime(value, TimeZoneInfo.FindSystemTimeZoneById(timeZone)).DateTime;

    private static DateTime Day(DateOnly date) => date.ToDateTime(TimeOnly.MinValue);

    /// <summary>Desde y Hasta del rango; con hora, como fecha y hora (RN-11-32).</summary>
    private static void RangeLabels(ExcelBook.ExcelSheet sheet, DateOnly from, string? fromTime, DateOnly to, string? toTime)
    {
        var (start, startKind) = ReportLabels.Cell(from, fromTime);
        var (end, endKind) = ReportLabels.Cell(to, toTime);

        sheet.Label("Desde", start, startKind);
        sheet.Label("Hasta", end, endKind);
    }

    private static ExcelColumn[] Columns(params (string Header, ColumnKind Kind, bool Total)[] columns) =>
        [.. columns.Select(c => new ExcelColumn(c.Header, c.Kind, c.Total))];

    public static byte[] Overview(OverviewExport data)
    {
        var book = new ExcelBook();
        var summary = book.AddSheet("Resumen", landscape: false);
        var salesSheet = book.AddSheet("Ventas");
        var collectionsSheet = book.AddSheet("Cobros y deudas");
        var paymentsSheet = book.AddSheet("Ventas y cobros");
        var cashSheet = book.AddSheet("Caja");
        var purchasesSheet = book.AddSheet("Compras");

        var sales = data.Sales;
        var salesTables = SalesSheet(salesSheet, sales);
        var collectionTables = CollectionsSheet(collectionsSheet, data.Collections);
        SalesPaymentsTable(paymentsSheet, "VentasCobros", data.SalesPayments, data.TimeZone, "Ventas y cobros");
        CashSheet(cashSheet, data.Cash, data.TimeZone);
        PurchasesSheet(purchasesSheet, data.Purchases);

        summary.Title("Informe integral");
        RangeLabels(summary, sales.From, sales.FromTime, sales.To, sales.ToTime);
        summary.Label("Días", sales.Days, ColumnKind.Integer);
        summary.Skip();

        if (sales.Comparison is { } comparison)
        {
            summary.Label("Período anterior", ReportLabels.Range(comparison.PreviousFrom, comparison.PreviousFromTime, comparison.PreviousTo, comparison.PreviousToTime));
            summary.Skip();
            summary.Table("Indicadores",
                Columns(("Indicador", ColumnKind.Text, false), ("Actual", ColumnKind.Money, false), ("Anterior", ColumnKind.Money, false),
                    ("Variación", ColumnKind.Money, false), ("Variación %", ColumnKind.Percent, false)),
                [.. comparison.Indicators.Select(i => Row(
                    IndicatorLabels.GetValueOrDefault(i.Key, i.Key), i.Current, i.Previous, i.Delta, i.DeltaPercent / 100))]);
        }

        var debt = data.Collections.Debt;
        summary.Table("Cobros",
            Columns(("Concepto", ColumnKind.Text, false), ("Valor", ColumnKind.Money, false)),
            [
                Row("Cobrado en el período (neto)", data.Collections.Collected.NetAmount),
                Row("Deuda abierta hoy", debt.OpenAmount),
                Row("Deuda generada en el período", debt.GeneratedAmount),
                Row("Cobro de deuda anterior", debt.DebtCollectedAmount),
                Row("Compras recibidas", data.Purchases.TotalAmount),
                Row("Diferencia neta de caja", data.Cash.NetDifferenceAmount),
            ]);
        summary.Label("Tasa de cobro", debt.CollectionRate, ColumnKind.Percent);

        summary.Chart(ChartKind.Bars, "Total vendido por día", salesTables.Daily, 0, [2], 6, 2);
        summary.Chart(ChartKind.Bars, "Cobrado por medio de pago", collectionTables.ByMethod, 0, [3], 6, 20);

        return book.Build();
    }

    public static byte[] SalesPayments(SalesPaymentsExport data)
    {
        var book = new ExcelBook();
        var sheet = book.AddSheet("Ventas y cobros");

        sheet.Title("Informe de ventas y cobros");
        RangeLabels(sheet, data.From, data.FromTime, data.To, data.ToTime);
        sheet.Label("Estado", data.Filter.Status is { } s ? Statuses.GetValueOrDefault(s, s) : "Todos");
        sheet.Label("Solo con deuda", data.Filter.WithDebt ? "Sí" : "No");
        sheet.Skip();
        SalesPaymentsTable(sheet, "VentasCobros", data.Sales, data.TimeZone, null);

        return book.Build();
    }

    /// <summary>Hojas: Resumen, Ventas (una fila por producto de cada venta), Cobros (una fila por cobro) y Productos.</summary>
    public static byte[] SalesSummary(SalesSummaryExport data)
    {
        var book = new ExcelBook();
        var summary = book.AddSheet("Resumen", landscape: false);
        var salesSheet = book.AddSheet("Ventas");
        var paymentsSheet = book.AddSheet("Cobros");
        var productsSheet = book.AddSheet("Productos");

        var sales = data.Sales;
        var totals = sales.Totals;
        var collected = data.Collections.Collected;
        var debt = data.Collections.Debt;

        summary.Title("Resumen de ventas");
        RangeLabels(summary, sales.From, sales.FromTime, sales.To, sales.ToTime);
        summary.Skip();
        summary.Table("Ventas",
            Columns(("Concepto", ColumnKind.Text, false), ("Valor", ColumnKind.Money, false)),
            [
                Row("Venta total", totals.TotalAmount),
                Row("Venta neta", totals.NetSalesAmount),
                Row("Ventas completadas", totals.SalesCount),
                Row("Promedio por venta", totals.AverageTicketAmount),
                Row("Cobrado neto", collected.NetAmount),
            ]);
        summary.Table("CobradoPorMedio",
            Columns(("Medio de cobro", ColumnKind.Text, false), ("Cobrado", ColumnKind.Money, true), ("Devuelto", ColumnKind.Money, true), ("Neto", ColumnKind.Money, true)),
            [.. data.Collections.ByPaymentMethod.Select(m => Row(m.Name, m.PaidAmount, m.RefundedAmount, m.NetAmount))]);
        summary.Table("AnulacionesYDeuda",
            Columns(("Concepto", ColumnKind.Text, false), ("Cantidad", ColumnKind.Integer, false), ("Importe", ColumnKind.Money, false)),
            [
                Row("Anulaciones de producto", totals.VoidCount, totals.VoidAmount),
                Row("Cortesías", totals.CourtesyCount, totals.CourtesyAmount),
                Row("Reintegros", totals.RefundCount, totals.RefundAmount),
                Row($"Deuda abierta hoy ({ReportPdfs.D(debt.AsOf)})", debt.OpenCount, debt.OpenAmount),
                Row("Deuda generada en el período", debt.GeneratedCount, debt.GeneratedAmount),
            ]);

        salesSheet.Title("Detalle de ventas");
        salesSheet.Table("DetalleVentas",
            Columns(("Venta", ColumnKind.Text, false), ("Fecha", ColumnKind.DateTime, false), ("Tipo", ColumnKind.Text, false),
                ("Mesa", ColumnKind.Integer, false), ("Empleado", ColumnKind.Text, false), ("Total venta", ColumnKind.Money, false),
                ("Cobrado venta", ColumnKind.Money, false), ("Saldo", ColumnKind.Money, false), ("Producto", ColumnKind.Text, false),
                ("Cantidad", ColumnKind.Integer, false), ("Precio unitario", ColumnKind.Money, false), ("Importe", ColumnKind.Money, true)),
            [.. data.Details.SelectMany(d => d.Items.Select(i => Row(
                d.Sale.Id.ToString(), Local(d.Sale.Date, data.TimeZone), d.Sale.SaleType == "TABLE" ? "Mesa" : "Directa", d.Sale.TableNumber,
                d.Sale.EmployeeName ?? "Sin empleado", d.Sale.TotalAmount, d.Sale.PaidAmount, d.Sale.BalanceAmount,
                i.Name, i.Quantity, i.UnitPrice, i.Amount)))],
            freezeHeader: true);

        paymentsSheet.Title("Cobros de las ventas");
        paymentsSheet.Table("CobrosVentas",
            Columns(("Venta", ColumnKind.Text, false), ("Cobro", ColumnKind.Text, false), ("Fecha cobro", ColumnKind.DateTime, false),
                ("Medio de cobro", ColumnKind.Text, false), ("Importe", ColumnKind.Money, true), ("Referencia", ColumnKind.Text, false), ("Usuario", ColumnKind.Text, false)),
            [.. data.Details.SelectMany(d => d.Sale.Payments.Select(p => Row(
                d.Sale.Id.ToString(), p.Id.ToString(), Local(p.PaidAt, data.TimeZone), p.PaymentMethodName, p.Amount, p.Reference, p.UserName)))],
            freezeHeader: true);

        productsSheet.Title("Productos vendidos");
        productsSheet.Table("ProductosVendidos",
            Columns(("Producto", ColumnKind.Text, false), ("Cantidad", ColumnKind.Integer, true), ("Total vendido", ColumnKind.Money, true)),
            [.. data.Products.Select(p => Row(p.Name, p.Quantity, p.Amount))],
            freezeHeader: true);

        return book.Build();
    }

    public static byte[] Debts(DebtsExport data)
    {
        var book = new ExcelBook();
        var summary = book.AddSheet("Deudas", landscape: false);
        var detail = book.AddSheet("Ventas con saldo");
        var debt = data.Debt;

        summary.Title("Deudas abiertas");
        summary.Label("Al día", Day(debt.AsOf), ColumnKind.Date);
        summary.Label("Ventas con saldo", debt.OpenCount, ColumnKind.Integer);
        summary.Label("Deuda total", debt.OpenAmount, ColumnKind.Money);
        summary.Skip();
        AgingAndEmployees(summary, debt, "DeudaAntiguedad", "DeudaEmpleado");

        SalesPaymentsTable(detail, "VentasConSaldo", data.Sales, data.TimeZone, null);

        return book.Build();
    }

    private static (TableRange Daily, TableRange Hourly) SalesSheet(ExcelBook.ExcelSheet sheet, SalesReport sales)
    {
        sheet.Title("Ventas");
        var daily = sheet.Table("PorDia",
            Columns(("Fecha", ColumnKind.Date, false), ("Ventas", ColumnKind.Integer, true), ("Total", ColumnKind.Money, true)),
            [.. sales.DailySales.Select(d => Row(Day(d.Date), d.SalesCount, d.TotalAmount))], freezeHeader: true);
        sheet.Chart(ChartKind.Line, "Total por día", daily, 0, [2], 5, 2);

        var hourly = BreakdownTable(sheet, "PorHora", "Hora", sales.Breakdowns.ByHour);
        sheet.Chart(ChartKind.Bars, "Venta neta por hora", hourly, 0, [2], 5, 20);
        BreakdownTable(sheet, "PorDiaSemana", "Día de la semana", sales.Breakdowns.ByWeekday);
        BreakdownTable(sheet, "PorTipo", "Tipo de venta", sales.Breakdowns.BySaleType);
        BreakdownTable(sheet, "PorEmpleado", "Empleado", sales.Breakdowns.ByEmployee);
        BreakdownTable(sheet, "PorMedioPago", "Medio de pago principal", sales.Breakdowns.ByPaymentMethod);

        sheet.Table("PorCategoria",
            Columns(("Categoría", ColumnKind.Text, false), ("Cantidad", ColumnKind.Integer, true), ("Importe", ColumnKind.Money, true)),
            [.. sales.Breakdowns.ByCategory.Select(c => Row(c.Name, c.Quantity, c.Amount))]);
        sheet.Table("MasVendidos",
            Columns(("Producto", ColumnKind.Text, false), ("Cantidad", ColumnKind.Integer, true), ("Importe", ColumnKind.Money, true)),
            [.. sales.TopProducts.Select(p => Row(p.Name, p.Quantity, p.Amount))]);

        return (daily, hourly);
    }

    private static TableRange BreakdownTable(ExcelBook.ExcelSheet sheet, string name, string header, IReadOnlyList<BreakdownLine> lines) =>
        sheet.Table(name,
            Columns((header, ColumnKind.Text, false), ("Ventas", ColumnKind.Integer, true), ("Venta neta", ColumnKind.Money, true)),
            [.. lines.Select(l => Row(l.Label, l.SalesCount, l.NetAmount))]);

    private static (TableRange ByMethod, TableRange ByDay) CollectionsSheet(ExcelBook.ExcelSheet sheet, CollectionsReport report)
    {
        sheet.Title("Cobros y deudas");
        var byMethod = sheet.Table("CobradoPorMedio",
            Columns(("Medio de pago", ColumnKind.Text, false), ("Cobrado", ColumnKind.Money, true), ("Devuelto", ColumnKind.Money, true), ("Neto", ColumnKind.Money, true)),
            [.. report.ByPaymentMethod.Select(m => Row(m.Name, m.PaidAmount, m.RefundedAmount, m.NetAmount))]);
        sheet.Chart(ChartKind.Bars, "Cobrado por medio de pago (neto)", byMethod, 0, [3], 6, 2);

        var byDay = sheet.Table("CobradoPorDia",
            Columns(("Fecha", ColumnKind.Date, false), ("Cobrado", ColumnKind.Money, true), ("Devuelto", ColumnKind.Money, true), ("Neto", ColumnKind.Money, true)),
            [.. report.ByDay.Select(d => Row(Day(d.Date), d.PaidAmount, d.RefundedAmount, d.NetAmount))]);

        AgingAndEmployees(sheet, report.Debt, "Antiguedad", "DeudaPorEmpleado");

        return (byMethod, byDay);
    }

    private static void AgingAndEmployees(ExcelBook.ExcelSheet sheet, DebtSummary debt, string agingName, string employeeName)
    {
        var aging = sheet.Table(agingName,
            Columns(("Antigüedad", ColumnKind.Text, false), ("Ventas", ColumnKind.Integer, true), ("Saldo", ColumnKind.Money, true)),
            [.. debt.ByAge.Select(a => Row(a.Label, a.Count, a.Amount))]);
        sheet.HighlightRed(aging, 2, whenPositive: true);

        var employees = sheet.Table(employeeName,
            Columns(("Empleado", ColumnKind.Text, false), ("Ventas", ColumnKind.Integer, true), ("Saldo", ColumnKind.Money, true)),
            [.. debt.ByEmployee.Select(e => Row(e.Label, e.Count, e.Amount))]);
        sheet.HighlightRed(employees, 2, whenPositive: true);
    }

    /// <summary>Una fila por cobro con los datos de la venta repetidos; la venta sin cobros ocupa una fila (RN-11-20).</summary>
    private static void SalesPaymentsTable(
        ExcelBook.ExcelSheet sheet, string tableName, IReadOnlyList<SalePaymentsEntry> sales, string timeZone, string? title)
    {
        if (title is not null)
        {
            sheet.Title(title);
        }

        var rows = new List<IReadOnlyList<object?>>();

        foreach (var sale in sales)
        {
            object?[] head =
            [
                sale.Id.ToString(), Local(sale.Date, timeZone), sale.SaleType == "TABLE" ? "Mesa" : "Directa", sale.TableNumber,
                sale.EmployeeName ?? "Sin empleado", Statuses.GetValueOrDefault(sale.Status, sale.Status),
                sale.TotalAmount, sale.AdjustedAmount, sale.PaidAmount, sale.RefundedAmount, sale.BalanceAmount,
            ];

            if (sale.Payments.Count == 0)
            {
                rows.Add([.. head, null, null, null, null, null, null, null]);
                continue;
            }

            rows.AddRange(sale.Payments.Select(p => (IReadOnlyList<object?>)
                [.. head, p.Id.ToString(), Local(p.PaidAt, timeZone), p.PaymentMethodName, p.Amount, p.Reference, p.UserName, p.CashRegisterSessionId.ToString()]));
        }

        var range = sheet.Table(tableName,
            Columns(("Venta", ColumnKind.Text, false), ("Fecha", ColumnKind.DateTime, false), ("Tipo", ColumnKind.Text, false),
                ("Mesa", ColumnKind.Integer, false), ("Empleado", ColumnKind.Text, false), ("Estado", ColumnKind.Text, false),
                ("Total venta", ColumnKind.Money, false), ("Ajustes", ColumnKind.Money, false), ("Cobrado venta", ColumnKind.Money, false),
                ("Reintegrado", ColumnKind.Money, false), ("Saldo", ColumnKind.Money, false), ("Cobro", ColumnKind.Text, false),
                ("Fecha cobro", ColumnKind.DateTime, false), ("Medio", ColumnKind.Text, false), ("Importe cobro", ColumnKind.Money, true),
                ("Referencia", ColumnKind.Text, false), ("Usuario", ColumnKind.Text, false), ("Sesión de caja", ColumnKind.Text, false)),
            rows, freezeHeader: true);
        sheet.HighlightRed(range, 10, whenPositive: true);
    }

    private static void CashSheet(ExcelBook.ExcelSheet sheet, CashReport cash, string timeZone)
    {
        sheet.Title("Caja");
        sheet.Label("Sesiones cerradas", cash.SessionCount, ColumnKind.Integer);
        sheet.Label("Faltantes", cash.ShortageAmount, ColumnKind.Money);
        sheet.Label("Sobrantes", cash.SurplusAmount, ColumnKind.Money);
        sheet.Label("Diferencia neta", cash.NetDifferenceAmount, ColumnKind.Money);
        sheet.Skip();

        var sessions = sheet.Table("Sesiones",
            Columns(("Sesión", ColumnKind.Text, false), ("Apertura", ColumnKind.DateTime, false), ("Cierre", ColumnKind.DateTime, false),
                ("Abrió", ColumnKind.Text, false), ("Cerró", ColumnKind.Text, false), ("Fondo inicial", ColumnKind.Money, false),
                ("Esperado", ColumnKind.Money, true), ("Contado", ColumnKind.Money, true), ("Diferencia", ColumnKind.Money, true)),
            [.. cash.Sessions.Select(s => Row(
                s.Id.ToString(), Local(s.OpenedAt, timeZone), Local(s.ClosedAt, timeZone), s.OpenedByUserName, s.ClosedByUserName,
                s.OpeningAmount, s.ExpectedClosingAmount, s.CountedClosingAmount, s.DifferenceAmount))]);
        sheet.HighlightRed(sessions, 8, whenPositive: false);

        sheet.Table("MovimientosManuales",
            Columns(("Usuario", ColumnKind.Text, false), ("Entradas", ColumnKind.Integer, true), ("Importe entradas", ColumnKind.Money, true),
                ("Salidas", ColumnKind.Integer, true), ("Importe salidas", ColumnKind.Money, true)),
            [.. cash.ManualMovements.Select(m => Row(m.UserName, m.CashInCount, m.CashInAmount, m.CashOutCount, m.CashOutAmount))]);
    }

    private static void PurchasesSheet(ExcelBook.ExcelSheet sheet, PurchasesReport purchases)
    {
        sheet.Title("Compras");
        sheet.Label("Órdenes recibidas", purchases.OrderCount, ColumnKind.Integer);
        sheet.Label("Importe total", purchases.TotalAmount, ColumnKind.Money);
        sheet.Skip();

        sheet.Table("PorProveedor",
            Columns(("Proveedor", ColumnKind.Text, false), ("Órdenes", ColumnKind.Integer, true), ("Importe", ColumnKind.Money, true)),
            [.. purchases.Suppliers.Select(s => Row(s.Name, s.OrderCount, s.Amount))]);
        sheet.Table("RankingGasto",
            Columns(("Ingrediente", ColumnKind.Text, false), ("Unidad", ColumnKind.Text, false), ("Cantidad", ColumnKind.Money, false), ("Importe", ColumnKind.Money, true)),
            [.. purchases.Ingredients.Select(i => Row(i.Name, i.BaseUnit, i.Quantity, i.Amount))]);
        sheet.Table("MargenTeorico",
            Columns(("Producto", ColumnKind.Text, false), ("Precio", ColumnKind.Money, false), ("Costo", ColumnKind.Money, false),
                ("Margen", ColumnKind.Money, false), ("Margen %", ColumnKind.Percent, false)),
            [.. purchases.Margins.Select(m => Row(m.Name, m.Price, m.CostAmount, m.MarginAmount, m.MarginPercent / 100))]);
    }
}
