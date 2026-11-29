using BuenaOnda.Api.Common;
using BuenaOnda.Application.Cash;
using BuenaOnda.Application.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Cash;

internal static class CashSessionEndpoints
{
    public static void MapCashSessionEndpoints(this IEndpointRouteBuilder routes)
    {
        // Cualquier rol opera la caja (RN-07-11).
        var sessions = routes.MapGroup("/cash-sessions")
            .WithTags("Caja")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        sessions.MapPost("/", OpenAsync)
            .WithName("OpenCashSession")
            .WithSummary("Abre la caja")
            .WithDescription(
                "ADMIN o CASHIER. El monto inicial, 0 o más, se redondea a dos decimales. Solo puede haber una "
                + "sesión abierta: si ya la hay responde 409.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        sessions.MapGet("/current", GetCurrentAsync)
            .WithName("GetCurrentCashSession")
            .WithSummary("Consulta la caja abierta")
            .WithDescription("ADMIN o CASHIER. Con la caja cerrada responde 404.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        sessions.MapPost("/{id:long}/movements", RecordMovementAsync)
            .WithName("RecordCashMovement")
            .WithSummary("Registra un ingreso o un egreso de efectivo")
            .WithDescription(
                "ADMIN o CASHIER. CASH_IN suma y CASH_OUT resta el importe, siempre positivo y redondeado a dos "
                + "decimales. Exige motivo. Con la caja cerrada responde 409; un egreso mayor que el efectivo "
                + "esperado, 422. No se edita ni elimina: se compensa con el movimiento inverso.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sessions.MapGet("/{id:long}/entries", ListEntriesAsync)
            .WithName("ListCashEntries")
            .WithSummary("Lista los asientos de una sesión de caja")
            .WithDescription(
                "ADMIN o CASHIER. Del más reciente al más antiguo. Paginado: page desde 1; pageSize 20 por "
                + "defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Created<CashSessionResponse>, ProblemHttpResult>> OpenAsync(
        OpenCashSessionRequest request,
        OpenCashSession openSession,
        CancellationToken cancellationToken)
    {
        var result = await openSession.ExecuteAsync(request.OpeningAmount!.Value, cancellationToken);

        // Sin Location: la consulta por identificador es solo para ADMIN y todavía no existe.
        return result.IsSuccess
            ? TypedResults.Created((string?)null, CashSessionResponse.From(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Created<CashEntryResponse>, ProblemHttpResult>> RecordMovementAsync(
        long id,
        RecordCashMovementRequest request,
        RecordCashMovement recordMovement,
        CancellationToken cancellationToken)
    {
        var result = await recordMovement.ExecuteAsync(
            id, request.EntryType!.Value, request.Amount!.Value, request.Description, cancellationToken);

        // Sin Location: no hay consulta de un asiento por identificador.
        return result.IsSuccess
            ? TypedResults.Created((string?)null, CashEntryResponse.From(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<Page<CashEntryResponse>>, ProblemHttpResult>> ListEntriesAsync(
        long id,
        int? page,
        int? pageSize,
        CashEntryQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(id, request.Value, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(new Page<CashEntryResponse>(
                [.. result.Value.Items.Select(CashEntryResponse.From)], result.Value.Total))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<CashSessionResponse>, ProblemHttpResult>> GetCurrentAsync(
        CashSessionQueries queries,
        CancellationToken cancellationToken)
    {
        var result = await queries.GetCurrentAsync(cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(CashSessionResponse.From(result.Value))
            : result.Error.ToProblem();
    }
}
