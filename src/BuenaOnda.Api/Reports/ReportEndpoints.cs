using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Api.Reports.Rendering;
using BuenaOnda.Application.Reports;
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
                + "Incluye ventas completadas, producto más vendido (top 10 por cantidad, neto de anulaciones), "
                + "promedio por venta y por día, anulaciones, cortesías y reintegros confirmados en el período, "
                + "y ventas por día. Con compare=true agrega el período anterior (igual longitud, inmediatamente previo) "
                + "y la variación de cada indicador. Desglosa la venta neta por tipo, empleado, medio de pago principal, "
                + "hora y día de la semana (cada uno suma la venta neta) y las ventas por categoría (netas de "
                + "anulaciones de producto, antes de descuentos y cortesías).");

        reports.MapGet("/sales/export", ExportSalesAsync)
            .WithName("ExportSalesReport")
            .WithSummary("Exporta el reporte de ventas a Excel")
            .WithDescription("Solo ADMIN. Mismos parámetros que el reporte; devuelve un archivo .xlsx.")
            .Produces(StatusCodes.Status200OK, contentType: ExcelBook.ContentType);
    }

    private static async Task<Results<Ok<SalesReportResponse>, ProblemHttpResult>> GetSalesAsync(
        DateOnly from,
        DateOnly to,
        GetSalesReport useCase,
        CancellationToken cancellationToken,
        bool compare = false)
    {
        var result = await useCase.ExecuteAsync(from, to, compare, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(SalesReportResponse.Of(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> ExportSalesAsync(
        DateOnly from,
        DateOnly to,
        GetSalesReport useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(from, to, cancellationToken: cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        return TypedResults.File(
            SalesReportSheets.Build(result.Value),
            ExcelBook.ContentType,
            $"reporte-ventas-{from:yyyy-MM-dd}_{to:yyyy-MM-dd}.xlsx");
    }
}
