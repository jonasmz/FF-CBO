using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Sales;

internal static class RefundEndpoints
{
    public static void MapRefundEndpoints(this IEndpointRouteBuilder routes)
    {
        var refunds = routes.MapGroup("/refunds")
            .WithTags("Reintegros")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        refunds.MapGet("/", ListAsync)
            .WithName("ListRefunds")
            .WithSummary("Lista los reintegros")
            .WithDescription(
                "ADMIN o CASHIER. Del más reciente al más antiguo, con sus líneas y devoluciones. Filtros "
                + "opcionales status (PENDING, CONFIRMED o CANCELLED) y saleId. Paginado: page desde 1; pageSize "
                + "20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        refunds.MapGet("/{id:long}", GetAsync)
            .WithName("GetRefund")
            .WithSummary("Consulta un reintegro")
            .WithDescription("ADMIN o CASHIER. Con sus líneas y devoluciones.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        refunds.MapPost("/{id:long}/confirm", ConfirmAsync)
            .WithName("ConfirmRefund")
            .WithSummary("Confirma un reintegro y registra sus devoluciones")
            .WithDescription(
                "Si la configuración exige aprobación, solo ADMIN (403); si no, ADMIN o CASHIER. Queda auditado. Solo en PENDING y con la caja abierta (409). Comprueba de nuevo las cantidades, los "
                + "importes unitarios y lo cobrado sin devolver. Las devoluciones, por cualquier medio activo, "
                + "deben sumar el total, y las de efectivo no pueden superar el que hay en la caja (422). Crea el "
                + "asiento REFUND negativo y, en las líneas con restock, devuelve stock según lo que consumió la "
                + "línea. Devuelve el reintegro.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        refunds.MapPost("/{id:long}/cancel", CancelAsync)
            .WithName("CancelRefund")
            .WithSummary("Cancela una solicitud de reintegro")
            .WithDescription(
                "ADMIN, o quien creó la solicitud (403), sin cuerpo. Solo en PENDING (409). Devuelve el "
                + "reintegro.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapGroup("/sales")
            .WithTags("Reintegros")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .MapPost("/{saleId:long}/refunds", RequestAsync)
            .WithName("RequestRefund")
            .WithSummary("Solicita un reintegro")
            .WithDescription(
                "ADMIN o CASHIER, en una venta COMPLETED (409 en otro caso). Si la configuración exige "
                + "aprobación queda PENDING y no toca la caja ni el stock; si no, se confirma en la misma operación "
                + "con las devoluciones de payments, con las mismas reglas que al confirmarlo. Cada línea indica cantidad, importe unitario y si repone stock. La cantidad, sumada "
                + "a la ya anulada, bonificada y reintegrada, no puede superar la vendida; el importe unitario, "
                + "el precio de la línea neto de descuentos; ni el total, lo cobrado y aún no devuelto (422).")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<Results<Ok<Page<RefundResponse>>, ProblemHttpResult>> ListAsync(
        string? status,
        long? saleId,
        int? page,
        int? pageSize,
        RefundQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        if (!TryParseStatus(status, out var requestedStatus))
        {
            return RefundErrors.InvalidStatus.ToProblem();
        }

        var result = await queries.ListAsync(requestedStatus, saleId, request.Value, cancellationToken);

        return TypedResults.Ok(new Page<RefundResponse>(
            [.. result.Items.Select(RefundResponse.From)], result.Total));
    }

    private static async Task<Results<Ok<RefundResponse>, ProblemHttpResult>> GetAsync(
        long id,
        RefundQueries queries,
        CancellationToken cancellationToken) =>
        ToResponse(await queries.GetAsync(id, cancellationToken));

    private static async Task<Results<Created<RefundResponse>, ProblemHttpResult>> RequestAsync(
        long saleId,
        RequestRefundRequest request,
        RequestRefund requestRefund,
        CancellationToken cancellationToken)
    {
        var result = await requestRefund.ExecuteAsync(
            saleId,
            [
                .. request.Items.Select(item => new RefundLine(
                    item.SaleItemId!.Value, item.Quantity!.Value, item.UnitAmount!.Value, item.Restock ?? false)),
            ],
            request.Reason,
            request.Payments?.Select(payment => new RefundPaymentInput(
                payment.PaymentMethodId!.Value, payment.Amount!.Value, payment.Reference)).ToList(),
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.Created($"/api/v1/refunds/{result.Value.Id}", RefundResponse.From(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<RefundResponse>, ProblemHttpResult>> ConfirmAsync(
        long id,
        ConfirmRefundRequest request,
        ConfirmRefund confirmRefund,
        CancellationToken cancellationToken) =>
        ToResponse(await confirmRefund.ExecuteAsync(
            id,
            [
                .. request.Payments.Select(payment => new RefundPaymentInput(
                    payment.PaymentMethodId!.Value, payment.Amount!.Value, payment.Reference)),
            ],
            cancellationToken));

    private static async Task<Results<Ok<RefundResponse>, ProblemHttpResult>> CancelAsync(
        long id,
        CancelRefund cancelRefund,
        CancellationToken cancellationToken) =>
        ToResponse(await cancelRefund.ExecuteAsync(id, cancellationToken));

    private static Results<Ok<RefundResponse>, ProblemHttpResult> ToResponse(Result<RefundDetails> result) =>
        result.IsSuccess
            ? TypedResults.Ok(RefundResponse.From(result.Value))
            : result.Error.ToProblem();

    // La consulta no pasa por el conversor JSON: aquí se leen los mismos códigos. Vacío no filtra.
    private static bool TryParseStatus(string? code, out RefundStatus? status)
    {
        status = code?.ToUpperInvariant() switch
        {
            "PENDING" => RefundStatus.Pending,
            "CONFIRMED" => RefundStatus.Confirmed,
            "CANCELLED" => RefundStatus.Cancelled,
            _ => null,
        };

        return status is not null || string.IsNullOrEmpty(code);
    }
}
