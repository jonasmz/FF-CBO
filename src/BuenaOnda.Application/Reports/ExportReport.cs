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
    IReadOnlyList<SalePaymentsEntry> Sales);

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
        DateOnly from, DateOnly to, string format, CancellationToken cancellationToken = default)
    {
        var report = await sales.ExecuteAsync(from, to, true, cancellationToken);

        if (report.IsFailure)
        {
            return report.Error;
        }

        var collected = await collections.ExecuteAsync(from, to, cancellationToken);

        if (collected.IsFailure)
        {
            return collected.Error;
        }

        var cashReport = await cash.ExecuteAsync(from, to, cancellationToken);

        if (cashReport.IsFailure)
        {
            return cashReport.Error;
        }

        var bought = await purchases.ExecuteAsync(from, to, cancellationToken);

        if (bought.IsFailure)
        {
            return bought.Error;
        }

        var list = await salesPayments.ExportAsync(from, to, new SalesPaymentsFilter(null, false, null, null), cancellationToken);

        if (list.IsFailure)
        {
            return list.Error;
        }

        return await AuditedAsync(
            new OverviewExport(calendar.TimeZone, report.Value, collected.Value, cashReport.Value, bought.Value, list.Value),
            "overview", format, from, to, null, cancellationToken);
    }

    public async Task<Result<SalesPaymentsExport>> SalesPaymentsAsync(
        DateOnly from, DateOnly to, SalesPaymentsFilter filter, string format, CancellationToken cancellationToken = default)
    {
        var list = await salesPayments.ExportAsync(from, to, filter, cancellationToken);

        if (list.IsFailure)
        {
            return list.Error;
        }

        return await AuditedAsync(
            new SalesPaymentsExport(calendar.TimeZone, from, to, filter, list.Value),
            "sales-payments", format, from, to, filter, cancellationToken);
    }

    public async Task<Result<DebtsExport>> DebtsAsync(string format, CancellationToken cancellationToken = default)
    {
        var today = calendar.Today;
        var summary = await collections.ExecuteAsync(today, today, cancellationToken);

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
            "debts", format, null, null, null, cancellationToken);
    }

    /// <summary>Registra la exportación (tipo, formato, rango y filtros; nunca los datos) y devuelve los datos.</summary>
    private Task<Result<T>> AuditedAsync<T>(
        T data, string type, string format, DateOnly? from, DateOnly? to, SalesPaymentsFilter? filter, CancellationToken cancellationToken)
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
                        ["from"] = from?.ToString("yyyy-MM-dd"),
                        ["to"] = to?.ToString("yyyy-MM-dd"),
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
