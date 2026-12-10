using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Api.Reports.Rendering;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using BuenaOnda.Application.Reports;
using BuenaOnda.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Reports;

internal static class ReportEndpoints
{
    public static void MapReportEndpoints(this IEndpointRouteBuilder routes)
    {
        var reports = routes.MapGroup("/reports")
            .WithTags("Reportes")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        reports.MapGet("/sales", GetSalesAsync)
            .WithName("GetSalesReport")
            .WithSummary("Reporte de ventas por rango de fechas")
            .WithDescription(
                "Solo ADMIN. from y to son fechas (AAAA-MM-DD) del restaurante, ambas incluidas; máximo 366 días. "
                + "fromTime y toTime (HH:mm) son opcionales: el rango pasa a ser [from fromTime, to toTime), con el fin excluido; "
                + "sin toTime llega al fin del día de to. Con horas los promedios diarios son null y el período anterior es el "
                + "tramo inmediatamente previo de igual duración. "
                + "Incluye ventas completadas, producto más vendido (top 10 por cantidad, neto de anulaciones), "
                + "promedio por venta y por día, anulaciones, cortesías y reintegros confirmados en el período, "
                + "y ventas por día. Con compare=true agrega el período anterior (igual longitud, inmediatamente previo) "
                + "y la variación de cada indicador. Desglosa la venta neta por tipo, empleado, medio de pago principal, "
                + "hora y día de la semana (cada uno suma la venta neta) y las ventas por categoría (netas de "
                + "anulaciones de producto, antes de descuentos y cortesías).");

        reports.MapGet("/collections", GetCollectionsAsync)
            .WithName("GetCollectionsReport")
            .WithSummary("Cobros del período y deuda abierta")
            .WithDescription(
                "Solo ADMIN. Cobrado en el período (por fecha de cobro, menos devoluciones de dinero confirmadas en él) "
                + "por medio de pago y por día. La deuda es una foto de hoy y no depende del período: ventas completadas "
                + "con saldo positivo, por antigüedad (0-7, 8-30, 31-60, más de 60 días) y por empleado; además la deuda "
                + "generada en el período, el cobro de deuda anterior y la tasa de cobro (cobrado de las ventas "
                + "completadas en el período entre su venta neta; null si es 0).");

        reports.MapGet("/sales-payments", GetSalesPaymentsAsync)
            .WithName("GetSalesPaymentsReport")
            .WithSummary("Ventas con el detalle de sus cobros")
            .WithDescription(
                "Solo ADMIN. Ventas completadas en el período y las que recibieron un cobro en él, cada una con sus "
                + "cobros (id, fecha, medio, importe, referencia, usuario y sesión de caja); una venta sin cobros trae la "
                + "lista vacía. Filtros combinables: status (OPEN, COMPLETED, CANCELLED), withDebt, paymentMethodId y "
                + "employeeId. Paginado: page desde 1; pageSize 20 por defecto y 100 como máximo.");

        reports.MapGet("/cash", GetCashAsync)
            .WithName("GetCashReport")
            .WithSummary("Caja del período")
            .WithDescription(
                "Solo ADMIN. Sesiones cerradas en el período con apertura, esperado, contado y diferencia (contado "
                + "menos esperado), totales de faltantes y sobrantes, y entradas y salidas manuales por usuario.");

        reports.MapGet("/purchases", GetPurchasesAsync)
            .WithName("GetPurchasesReport")
            .WithSummary("Compras y margen teórico")
            .WithDescription(
                "Solo ADMIN. Órdenes recibidas en el período por proveedor, ranking de ingredientes por gasto y margen "
                + "teórico actual por producto (precio menos costo de su receta; null sin receta o con un ingrediente "
                + "sin costo). El margen es informativo y no depende del período.");

        reports.MapGet("/overview/export", ExportOverviewAsync)
            .WithName("ExportOverviewReport")
            .WithSummary("Exporta el informe integral")
            .WithDescription(
                "Solo ADMIN. from, to y format (xlsx o pdf). Hojas: Resumen con tendencia, Ventas, Cobros y deudas, "
                + "Ventas y cobros, Caja y Compras. Tope de 20 000 ventas: si se supera, 422 reports.too_large.")
            .Produces(StatusCodes.Status200OK, contentType: ExcelBook.ContentType);

        reports.MapGet("/sales-summary/export", ExportSalesSummaryAsync)
            .WithName("ExportSalesSummaryReport")
            .WithSummary("Exporta el resumen de ventas del período")
            .WithDescription(
                "Solo ADMIN. from, to y format (xlsx o pdf). Venta total y neta, ventas completadas, promedio por venta, "
                + "cobrado por medio, anulaciones, cortesías, reintegros y deuda; el detalle de cada venta completada en el "
                + "período con sus productos y cobros; y los productos vendidos. Tope de 20 000 ventas: si se supera, 422 reports.too_large.")
            .Produces(StatusCodes.Status200OK, contentType: ExcelBook.ContentType);

        reports.MapGet("/sales-payments/export", ExportSalesPaymentsAsync)
            .WithName("ExportSalesPaymentsReport")
            .WithSummary("Exporta el informe de ventas y cobros")
            .WithDescription(
                "Solo ADMIN. Mismos filtros que /reports/sales-payments, sin paginar; una fila por cobro repitiendo los "
                + "datos de la venta. Tope de 20 000 ventas: si se supera, 422 reports.too_large.")
            .Produces(StatusCodes.Status200OK, contentType: ExcelBook.ContentType);

        reports.MapGet("/debts/export", ExportDebtsAsync)
            .WithName("ExportDebtsReport")
            .WithSummary("Exporta las deudas abiertas")
            .WithDescription("Solo ADMIN. Foto de hoy: deuda por antigüedad y empleado, y las ventas con saldo.")
            .Produces(StatusCodes.Status200OK, contentType: ExcelBook.ContentType);

        reports.MapGet("/sales/export", ExportSalesAsync)
            .WithName("ExportSalesReport")
            .WithSummary("Exporta el reporte de ventas a Excel")
            .WithDescription("Solo ADMIN. Mismos parámetros que el reporte; devuelve un archivo .xlsx.")
            .Produces(StatusCodes.Status200OK, contentType: ExcelBook.ContentType);
    }

    private static async Task<Results<Ok<SalesReportResponse>, ProblemHttpResult>> GetSalesAsync(
        DateOnly from,
        TimeOnly? fromTime,
        DateOnly to,
        TimeOnly? toTime,
        GetSalesReport useCase,
        CancellationToken cancellationToken,
        bool compare = false)
    {
        var result = await useCase.ExecuteAsync(new ReportRangeInput(from, fromTime, to, toTime), compare, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(SalesReportResponse.Of(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<CollectionsReport>, ProblemHttpResult>> GetCollectionsAsync(
        DateOnly from,
        TimeOnly? fromTime,
        DateOnly to,
        TimeOnly? toTime,
        GetCollectionsReport useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(new ReportRangeInput(from, fromTime, to, toTime), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<Page<SalePaymentsEntry>>, ProblemHttpResult>> GetSalesPaymentsAsync(
        DateOnly from,
        TimeOnly? fromTime,
        DateOnly to,
        TimeOnly? toTime,
        string? status,
        bool? withDebt,
        long? paymentMethodId,
        long? employeeId,
        int? page,
        int? pageSize,
        GetSalesPaymentsReport useCase,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await useCase.ExecuteAsync(
            new ReportRangeInput(from, fromTime, to, toTime),
            new SalesPaymentsFilter(status, withDebt == true, paymentMethodId, employeeId),
            request.Value,
            cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<CashReport>, ProblemHttpResult>> GetCashAsync(
        DateOnly from,
        TimeOnly? fromTime,
        DateOnly to,
        TimeOnly? toTime,
        GetCashReport useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(new ReportRangeInput(from, fromTime, to, toTime), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<PurchasesReport>, ProblemHttpResult>> GetPurchasesAsync(
        DateOnly from,
        TimeOnly? fromTime,
        DateOnly to,
        TimeOnly? toTime,
        GetPurchasesReport useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(new ReportRangeInput(from, fromTime, to, toTime), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> ExportSalesAsync(
        DateOnly from,
        TimeOnly? fromTime,
        DateOnly to,
        TimeOnly? toTime,
        GetSalesReport useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(new ReportRangeInput(from, fromTime, to, toTime), cancellationToken: cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        return TypedResults.File(
            SalesReportSheets.Build(result.Value),
            ExcelBook.ContentType,
            $"reporte-ventas-{ReportLabels.FileRange(from, fromTime, to, toTime)}.xlsx");
    }

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> ExportOverviewAsync(
        DateOnly from,
        TimeOnly? fromTime,
        DateOnly to,
        TimeOnly? toTime,
        string? format,
        ExportReport useCase,
        IConfiguration configuration,
        ICurrentUser currentUser,
        IUserAdministration users,
        CancellationToken cancellationToken)
    {
        var parsed = Format(format);

        if (parsed.IsFailure)
        {
            return parsed.Error.ToProblem();
        }

        var result = await useCase.OverviewAsync(new ReportRangeInput(from, fromTime, to, toTime), parsed.Value, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        var name = $"informe-integral-{ReportLabels.FileRange(from, fromTime, to, toTime)}";

        if (parsed.Value != ExportReport.PdfFormat)
        {
            return TypedResults.File(ReportWorkbooks.Overview(result.Value), ExcelBook.ContentType, $"{name}.xlsx");
        }

        var (restaurant, user) = await HeaderAsync(configuration, currentUser, users, cancellationToken);

        return TypedResults.File(ReportPdfs.Overview(result.Value, restaurant, user), PdfContentType, $"{name}.pdf");
    }

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> ExportSalesSummaryAsync(
        DateOnly from,
        TimeOnly? fromTime,
        DateOnly to,
        TimeOnly? toTime,
        string? format,
        ExportReport useCase,
        IConfiguration configuration,
        ICurrentUser currentUser,
        IUserAdministration users,
        CancellationToken cancellationToken)
    {
        var parsed = Format(format);

        if (parsed.IsFailure)
        {
            return parsed.Error.ToProblem();
        }

        var result = await useCase.SalesSummaryAsync(new ReportRangeInput(from, fromTime, to, toTime), parsed.Value, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        var name = $"resumen-ventas-{ReportLabels.FileRange(from, fromTime, to, toTime)}";

        if (parsed.Value != ExportReport.PdfFormat)
        {
            return TypedResults.File(ReportWorkbooks.SalesSummary(result.Value), ExcelBook.ContentType, $"{name}.xlsx");
        }

        var (restaurant, user) = await HeaderAsync(configuration, currentUser, users, cancellationToken);

        return TypedResults.File(ReportPdfs.SalesSummary(result.Value, restaurant, user), PdfContentType, $"{name}.pdf");
    }

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> ExportSalesPaymentsAsync(
        DateOnly from,
        TimeOnly? fromTime,
        DateOnly to,
        TimeOnly? toTime,
        string? status,
        bool? withDebt,
        long? paymentMethodId,
        long? employeeId,
        string? format,
        ExportReport useCase,
        IConfiguration configuration,
        ICurrentUser currentUser,
        IUserAdministration users,
        CancellationToken cancellationToken)
    {
        var parsed = Format(format);

        if (parsed.IsFailure)
        {
            return parsed.Error.ToProblem();
        }

        var result = await useCase.SalesPaymentsAsync(
            new ReportRangeInput(from, fromTime, to, toTime), new SalesPaymentsFilter(status, withDebt == true, paymentMethodId, employeeId), parsed.Value, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        var name = $"ventas-y-cobros-{ReportLabels.FileRange(from, fromTime, to, toTime)}";

        if (parsed.Value != ExportReport.PdfFormat)
        {
            return TypedResults.File(ReportWorkbooks.SalesPayments(result.Value), ExcelBook.ContentType, $"{name}.xlsx");
        }

        var (restaurant, user) = await HeaderAsync(configuration, currentUser, users, cancellationToken);

        return TypedResults.File(ReportPdfs.SalesPayments(result.Value, restaurant, user), PdfContentType, $"{name}.pdf");
    }

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> ExportDebtsAsync(
        string? format,
        ExportReport useCase,
        IRestaurantCalendar calendar,
        IConfiguration configuration,
        ICurrentUser currentUser,
        IUserAdministration users,
        CancellationToken cancellationToken)
    {
        var parsed = Format(format);

        if (parsed.IsFailure)
        {
            return parsed.Error.ToProblem();
        }

        var result = await useCase.DebtsAsync(parsed.Value, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        if (parsed.Value != ExportReport.PdfFormat)
        {
            return TypedResults.File(ReportWorkbooks.Debts(result.Value), ExcelBook.ContentType, $"deudas-{calendar.Today:yyyy-MM-dd}.xlsx");
        }

        var (restaurant, user) = await HeaderAsync(configuration, currentUser, users, cancellationToken);

        return TypedResults.File(ReportPdfs.Debts(result.Value, restaurant, user), PdfContentType, $"deudas-{calendar.Today:yyyy-MM-dd}.pdf");
    }

    private static Result<string> Format(string? format) => ExportReport.ParseFormat(format ?? ExportReport.XlsxFormat);

    private const string PdfContentType = PdfDoc.ContentType;

    /// <summary>Nombre del restaurante (configurable) y correo de quien genera el informe, para el encabezado del PDF.</summary>
    private static async Task<(string Restaurant, string User)> HeaderAsync(
        IConfiguration configuration, ICurrentUser currentUser, IUserAdministration users, CancellationToken cancellationToken)
    {
        var account = currentUser.UserId is { } id ? await users.FindAsync(id, cancellationToken) : null;

        return (configuration["Restaurant:Name"] ?? "Buena Onda", account?.Email ?? "—");
    }
}
