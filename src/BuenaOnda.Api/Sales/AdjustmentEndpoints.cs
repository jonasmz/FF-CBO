using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Sales;

internal static class AdjustmentEndpoints
{
    public static void MapAdjustmentEndpoints(this IEndpointRouteBuilder routes)
    {
        var adjustments = routes.MapGroup("/adjustments")
            .WithTags("Anulaciones y cortesías")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        adjustments.MapGet("/", ListAsync)
            .WithName("ListAdjustments")
            .WithSummary("Lista las anulaciones y cortesías")
            .WithDescription(
                "ADMIN o CASHIER. Del más reciente al más antiguo. Filtros opcionales status (PENDING, CONFIRMED o "
                + "CANCELLED) y saleId. Paginado: page desde 1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        adjustments.MapPost("/{id:long}/confirm", ConfirmAsync)
            .WithName("ConfirmAdjustment")
            .WithSummary("Confirma una anulación o cortesía")
            .WithDescription(
                "Si la configuración exige aprobación, solo ADMIN (403); si no, ADMIN o CASHIER. Queda auditado, sin cuerpo. Solo en PENDING (409). Recalcula el importe y comprueba de nuevo la "
                + "cantidad de la línea y el saldo (422). En una venta OPEN, el asiento y el stock se resuelven "
                + "al completarla. En una COMPLETED exige la caja abierta (409), crea el asiento negativo y, en "
                + "una anulación con restock, devuelve stock según lo que consumió la línea. Devuelve el ajuste.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        adjustments.MapPost("/{id:long}/cancel", CancelAsync)
            .WithName("CancelAdjustment")
            .WithSummary("Cancela una solicitud de ajuste")
            .WithDescription(
                "ADMIN, o quien creó la solicitud (403), sin cuerpo. Solo en PENDING (409). Devuelve el ajuste.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapGroup("/sales")
            .WithTags("Anulaciones y cortesías")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .MapPost("/{saleId:long}/adjustments", RequestAsync)
            .WithName("RequestAdjustment")
            .WithSummary("Solicita una anulación o cortesía")
            .WithDescription(
                "ADMIN o CASHIER, en una venta OPEN o COMPLETED (409 si está cancelada). Si la configuración exige "
                + "aprobación queda PENDING y no toca la caja ni el stock; si no, se confirma en la misma operación, "
                + "con las mismas reglas que al confirmarlo. PRODUCT_VOID exige saleItemId y quantity; COURTESY admite una línea con "
                + "su cantidad o la venta completa, y no admite restock (400). El importe de línea descuenta la "
                + "parte proporcional de los descuentos; el de la venta completa es su saldo pendiente. La "
                + "cantidad, sumada a la ya confirmada, no puede superar la vendida, ni el importe el saldo (422).")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<Results<Ok<Page<AdjustmentResponse>>, ProblemHttpResult>> ListAsync(
        string? status,
        long? saleId,
        int? page,
        int? pageSize,
        AdjustmentQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        if (!TryParseStatus(status, out var requestedStatus))
        {
            return AdjustmentErrors.InvalidStatus.ToProblem();
        }

        var result = await queries.ListAsync(requestedStatus, saleId, request.Value, cancellationToken);

        return TypedResults.Ok(new Page<AdjustmentResponse>(
            [.. result.Items.Select(AdjustmentResponse.From)], result.Total));
    }

    private static async Task<Results<Created<AdjustmentResponse>, ProblemHttpResult>> RequestAsync(
        long saleId,
        RequestAdjustmentRequest request,
        RequestAdjustment requestAdjustment,
        CancellationToken cancellationToken)
    {
        var result = await requestAdjustment.ExecuteAsync(
            saleId,
            request.AdjustmentType!.Value,
            request.SaleItemId,
            request.Quantity,
            request.Restock ?? false,
            request.Reason,
            cancellationToken);

        // Sin Location: no hay consulta de un ajuste por identificador.
        return result.IsSuccess
            ? TypedResults.Created((string?)null, AdjustmentResponse.From(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<AdjustmentResponse>, ProblemHttpResult>> ConfirmAsync(
        long id,
        ConfirmAdjustment confirmAdjustment,
        CancellationToken cancellationToken) =>
        ToResponse(await confirmAdjustment.ExecuteAsync(id, cancellationToken));

    private static async Task<Results<Ok<AdjustmentResponse>, ProblemHttpResult>> CancelAsync(
        long id,
        CancelAdjustment cancelAdjustment,
        CancellationToken cancellationToken) =>
        ToResponse(await cancelAdjustment.ExecuteAsync(id, cancellationToken));

    private static Results<Ok<AdjustmentResponse>, ProblemHttpResult> ToResponse(
        Result<AdjustmentDetails> result) =>
        result.IsSuccess
            ? TypedResults.Ok(AdjustmentResponse.From(result.Value))
            : result.Error.ToProblem();

    // La consulta no pasa por el conversor JSON: aquí se leen los mismos códigos. Vacío no filtra.
    private static bool TryParseStatus(string? code, out AdjustmentStatus? status)
    {
        status = code?.ToUpperInvariant() switch
        {
            "PENDING" => AdjustmentStatus.Pending,
            "CONFIRMED" => AdjustmentStatus.Confirmed,
            "CANCELLED" => AdjustmentStatus.Cancelled,
            _ => null,
        };

        return status is not null || string.IsNullOrEmpty(code);
    }
}
