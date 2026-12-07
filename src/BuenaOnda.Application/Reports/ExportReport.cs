using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Reports;

/// <summary>Datos del informe integral: los mismos de las consultas en pantalla (RN-11-19).</summary>
public sealed record OverviewExport(
    string TimeZone,
    SalesReport Sales,
    CollectionsReport Collections,
    CashReport Cash,
    PurchasesReport Purchases,
    IReadOnlyList<SalePaymentsEntry> SalesPayments);

/// <summary>Datos del informe de ventas y cobros: una entrada por venta, con sus cobros.</summary>
public sealed record SalesPaymentsExport(
    string TimeZone,
    DateOnly From,
    DateOnly To,
    SalesPaymentsFilter Filter,
    IReadOnlyList<SalePaymentsEntry> Sales,
    string? FromTime = null,
    string? ToTime = null);

/// <summary>
/// Datos del resumen de ventas del período: totales, cobros por medio, anulaciones, cortesías, reintegros y deuda,
/// el detalle de cada venta completada en el período y los productos vendidos.
/// </summary>
public sealed record SalesSummaryExport(
    string TimeZone,
    SalesReport Sales,
    CollectionsReport Collections,
    IReadOnlyList<SaleDetail> Details,
    IReadOnlyList<TopProduct> Products);

/// <summary>Datos del informe de deudas: foto de hoy y las ventas con saldo.</summary>
public sealed record DebtsExport(string TimeZone, DebtSummary Debt, IReadOnlyList<SalePaymentsEntry> Sales);

/// <summary>
/// Arma los datos de cada informe exportable reutilizando las consultas de pantalla y deja el evento
/// <c>reports.exported</c> (RN-11-19 a RN-11-21). Solo ADMIN.
/// </summary>
public sealed class ExportReport(
    GetSalesReport sales,
    GetCollectionsReport collections,
    GetCashReport cash,
    GetPurchasesReport purchases,
    GetSalesPaymentsReport salesPayments,
    IRestaurantCalendar calendar,
    ICurrentUser currentUser,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public const string XlsxFormat = "xlsx";
    public const string PdfFormat = "pdf";

    /// <summary>Formato en minúsculas, o <see cref="ReportErrors.InvalidFormat"/>.</summary>
    public static Result<string> ParseFormat(string? format)
    {
        var value = format?.Trim().ToLowerInvariant();

        return value is XlsxFormat or PdfFormat ? value : ReportErrors.InvalidFormat;
    }

    public async Task<Result<OverviewExport>> OverviewAsync(
        ReportRangeInput range, string format, CancellationToken cancellationToken = default)
    {
        var report = await sales.ExecuteAsync(range, true, cancellationToken);

        if (report.IsFailure)
        {
            return report.Error;
        }

        var collected = await collections.ExecuteAsync(range, cancellationToken);

        if (collected.IsFailure)
        {
            return collected.Error;
        }

        var cashReport = await cash.ExecuteAsync(range, cancellationToken);

        if (cashReport.IsFailure)
        {
            return cashReport.Error;
        }

        var bought = await purchases.ExecuteAsync(range, cancellationToken);

        if (bought.IsFailure)
        {
            return bought.Error;
        }

        var list = await salesPayments.ExportAsync(range, new SalesPaymentsFilter(null, false, null, null), cancellationToken);

        if (list.IsFailure)
        {
            return list.Error;
        }

        return await AuditedAsync(
            new OverviewExport(calendar.TimeZone, report.Value, collected.Value, cashReport.Value, bought.Value, list.Value),
            "overview", format, range, null, cancellationToken);
    }

    public async Task<Result<SalesPaymentsExport>> SalesPaymentsAsync(
        ReportRangeInput range, SalesPaymentsFilter filter, string format, CancellationToken cancellationToken = default)
    {
        var list = await salesPayments.ExportAsync(range, filter, cancellationToken);

        if (list.IsFailure)
        {
            return list.Error;
        }

        return await AuditedAsync(
            new SalesPaymentsExport(
                calendar.TimeZone, range.From, range.To, filter, list.Value,
                ReportRange.Format(range.FromTime), ReportRange.Format(range.ToTime)),
            "sales-payments", format, range, filter, cancellationToken);
    }

    public async Task<Result<SalesSummaryExport>> SalesSummaryAsync(
        ReportRangeInput range, string format, CancellationToken cancellationToken = default)
    {
        var report = await sales.ExecuteAsync(range, false, cancellationToken);

        if (report.IsFailure)
        {
            return report.Error;
        }

        var collected = await collections.ExecuteAsync(range, cancellationToken);

        if (collected.IsFailure)
        {
            return collected.Error;
        }

        var list = await salesPayments.ExportAsync(range, new SalesPaymentsFilter("COMPLETED", false, null, null), cancellationToken);

        if (list.IsFailure)
        {
            return list.Error;
        }

        // La consulta también trae ventas completadas antes que recibieron un cobro en el período: aquí solo las completadas en él.
        var resolved = ReportRange.Create(range, TimeZoneInfo.FindSystemTimeZoneById(calendar.TimeZone)).Value;
        var completed = list.Value.Where(s => s.Date >= resolved.Start && s.Date < resolved.End).ToList();
        var items = (await salesPayments.GetItemsAsync([.. completed.Select(s => s.Id)], cancellationToken)).ToLookup(i => i.SaleId);

        var details = completed.Select(s => new SaleDetail(s, [.. items[s.Id]])).ToList();
        var products = details
            .SelectMany(d => d.Items)
            .GroupBy(i => i.MenuItemId)
            .Select(g => new TopProduct(g.Key, g.First().Name, g.Sum(i => i.Quantity), g.Sum(i => i.Amount)))
            .OrderByDescending(p => p.Quantity).ThenByDescending(p => p.Amount).ThenBy(p => p.Name)
            .ToList();

        return await AuditedAsync(
            new SalesSummaryExport(calendar.TimeZone, report.Value, collected.Value, details, products),
            "sales-summary", format, range, null, cancellationToken);
    }

    public async Task<Result<DebtsExport>> DebtsAsync(string format, CancellationToken cancellationToken = default)
    {
        var today = calendar.Today;
        var summary = await collections.ExecuteAsync(new ReportRangeInput(today, today), cancellationToken);

        if (summary.IsFailure)
        {
            return summary.Error;
        }

        var list = await salesPayments.ListOpenDebtsAsync(cancellationToken);

        if (list.IsFailure)
        {
            return list.Error;
        }

        return await AuditedAsync(
            new DebtsExport(calendar.TimeZone, summary.Value.Debt, list.Value),
            "debts", format, null, null, cancellationToken);
    }

    /// <summary>Registra la exportación (tipo, formato, rango y filtros; nunca los datos) y devuelve los datos.</summary>
    private Task<Result<T>> AuditedAsync<T>(
        T data, string type, string format, ReportRangeInput? range, SalesPaymentsFilter? filter, CancellationToken cancellationToken)
        where T : notnull =>
        unitOfWork.ExecuteAsync<T>(
            _ =>
            {
                if (currentUser.Role != Role.Admin)
                {
                    return Task.FromResult<Result<T>>(ReportErrors.AdminOnly);
                }

                audit.Write(new AuditEntry("reports.exported", "Report")
                {
                    Metadata = new Dictionary<string, object?>
                    {
                        ["type"] = type,
                        ["format"] = format,
                        ["from"] = range?.From.ToString("yyyy-MM-dd"),
                        ["fromTime"] = ReportRange.Format(range?.FromTime),
                        ["to"] = range?.To.ToString("yyyy-MM-dd"),
                        ["toTime"] = ReportRange.Format(range?.ToTime),
                        ["status"] = filter?.Status,
                        ["withDebt"] = filter?.WithDebt,
                        ["paymentMethodId"] = filter?.PaymentMethodId,
                        ["employeeId"] = filter?.EmployeeId,
                    },
                });

                return Task.FromResult<Result<T>>(data);
            },
            cancellationToken);
}
