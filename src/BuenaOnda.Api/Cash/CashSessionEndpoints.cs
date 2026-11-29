using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Cash;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Cash;

internal static class CashSessionEndpoints
{
    private const string GetCashSessionRoute = "GetCashSession";

    public static void MapCashSessionEndpoints(this IEndpointRouteBuilder routes)
    {
        // Cualquier rol opera la caja (RN-07-11); el historial es solo para ADMIN.
        var sessions = routes.MapGroup("/cash-sessions")
            .WithTags("Caja")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        sessions.MapGet("/", ListAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("ListCashSessions")
            .WithSummary("Lista las sesiones de caja")
            .WithDescription(
                "Solo ADMIN. De la apertura más reciente a la más antigua. Paginado: page desde 1; pageSize 20 "
                + "por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        sessions.MapGet("/{id:long}", GetAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName(GetCashSessionRoute)
            .WithSummary("Consulta una sesión de caja")
            .WithDescription("Solo ADMIN. Incluye el arqueo si está cerrada.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        sessions.MapGet("/{id:long}/summary", GetSummaryAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("GetCashSessionSummary")
            .WithSummary("Consulta el arqueo completo de una sesión")
            .WithDescription(
                "Solo ADMIN. Sesión abierta o cerrada: cobros y devoluciones por medio de pago, movimientos "
                + "manuales, efectivo esperado y resultado de ventas (ventas, anulaciones, cortesías y "
                + "reintegros).")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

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

        sessions.MapPost("/{id:long}/close", CloseAsync)
            .WithName("CloseCashSession")
            .WithSummary("Cierra la caja con su arqueo")
            .WithDescription(
                "ADMIN o CASHIER. Recibe el efectivo contado, 0 o más, redondeado a dos decimales, y guarda el "
                + "esperado y la diferencia (contado menos esperado). Una sesión cerrada no se reabre ni admite "
                + "operaciones: cerrarla de nuevo responde 409.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<Page<CashSessionResponse>>, ProblemHttpResult>> ListAsync(
        int? page,
        int? pageSize,
        CashSessionQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(request.Value, cancellationToken);

        return TypedResults.Ok(new Page<CashSessionResponse>(
            [.. result.Items.Select(CashSessionResponse.From)], result.Total));
    }

    private static async Task<Results<Ok<CashSessionResponse>, ProblemHttpResult>> GetAsync(
        long id,
        CashSessionQueries queries,
        CancellationToken cancellationToken) =>
        ToResponse(await queries.GetAsync(id, cancellationToken));

    private static async Task<Results<Ok<CashSessionSummaryResponse>, ProblemHttpResult>> GetSummaryAsync(
        long id,
        GetCashSessionSummary getSummary,
        CancellationToken cancellationToken)
    {
        var result = await getSummary.ExecuteAsync(id, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(CashSessionSummaryResponse.From(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<CashSessionResponse>, ProblemHttpResult>> CloseAsync(
        long id,
        CloseCashSessionRequest request,
        CloseCashSession closeSession,
        CancellationToken cancellationToken) =>
        ToResponse(await closeSession.ExecuteAsync(id, request.CountedAmount!.Value, cancellationToken));

    private static async Task<Results<CreatedAtRoute<CashSessionResponse>, ProblemHttpResult>> OpenAsync(
        OpenCashSessionRequest request,
        OpenCashSession openSession,
        CancellationToken cancellationToken)
    {
        var result = await openSession.ExecuteAsync(request.OpeningAmount!.Value, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        var session = CashSessionResponse.From(result.Value);
        return TypedResults.CreatedAtRoute(session, GetCashSessionRoute, new { id = session.Id });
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
        CancellationToken cancellationToken) =>
        ToResponse(await queries.GetCurrentAsync(cancellationToken));

    private static Results<Ok<CashSessionResponse>, ProblemHttpResult> ToResponse(
        Result<CashSessionDetails> result) =>
        result.IsSuccess
            ? TypedResults.Ok(CashSessionResponse.From(result.Value))
            : result.Error.ToProblem();
}
