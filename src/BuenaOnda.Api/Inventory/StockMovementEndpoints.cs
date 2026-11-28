using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Inventory;

internal static class StockMovementEndpoints
{
    public static void MapStockMovementEndpoints(this IEndpointRouteBuilder routes)
    {
        var ingredient = routes.MapGroup("/ingredients/{id:long}")
            .WithTags("Movimientos de stock")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        ingredient.MapGet("/movements", ListAsync)
            .WithName("ListStockMovements")
            .WithSummary("Lista los movimientos de un ingrediente")
            .WithDescription(
                "Solo ADMIN. Del más reciente al más antiguo. Paginado: page desde 1; pageSize 20 por defecto "
                + "y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        ingredient.MapPost("/waste", RecordWasteAsync)
            .WithName("RecordWaste")
            .WithSummary("Registra una merma")
            .WithDescription(
                "Solo ADMIN. Resta del stock la cantidad indicada, que puede dejarlo negativo. Exige motivo. "
                + "Un ingrediente inactivo responde 422. No se edita ni elimina: se corrige con un ajuste.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        ingredient.MapPost("/adjustments", RecordAdjustmentAsync)
            .WithName("RecordStockAdjustment")
            .WithSummary("Registra un ajuste de stock")
            .WithDescription(
                "Solo ADMIN. Suma la cantidad al stock, o la resta si es negativa; sirve también para cargar "
                + "el saldo inicial. Exige motivo. Un ingrediente inactivo responde 422. No se edita ni "
                + "elimina: se corrige con otro ajuste.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<Results<Ok<Page<StockMovementResponse>>, ProblemHttpResult>> ListAsync(
        long id,
        int? page,
        int? pageSize,
        StockMovementQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(id, request.Value, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(new Page<StockMovementResponse>(
                [.. result.Value.Items.Select(StockMovementResponse.From)], result.Value.Total))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Created<StockMovementResponse>, ProblemHttpResult>> RecordWasteAsync(
        long id,
        RecordWasteRequest request,
        ManualStockMovements movements,
        CancellationToken cancellationToken) =>
        ToResponse(await movements.RecordWasteAsync(
            id, request.Quantity!.Value, request.Reason, cancellationToken));

    private static async Task<Results<Created<StockMovementResponse>, ProblemHttpResult>> RecordAdjustmentAsync(
        long id,
        RecordAdjustmentRequest request,
        ManualStockMovements movements,
        CancellationToken cancellationToken) =>
        ToResponse(await movements.RecordAdjustmentAsync(
            id, request.QuantityDelta!.Value, request.Reason, cancellationToken));

    // Sin Location: no hay consulta de un movimiento por identificador.
    private static Results<Created<StockMovementResponse>, ProblemHttpResult> ToResponse(
        Result<StockMovement> result) =>
        result.IsSuccess
            ? TypedResults.Created(
                (string?)null, StockMovementResponse.From(StockMovementDetails.From(result.Value)))
            : result.Error.ToProblem();
}
