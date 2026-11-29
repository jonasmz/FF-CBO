using BuenaOnda.Api.Common;
using BuenaOnda.Application.Cash;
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
