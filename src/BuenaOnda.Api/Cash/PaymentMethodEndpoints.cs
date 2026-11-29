using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Cash;
using BuenaOnda.Application.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Cash;

internal static class PaymentMethodEndpoints
{
    public static void MapPaymentMethodEndpoints(this IEndpointRouteBuilder routes)
    {
        var paymentMethods = routes.MapGroup("/payment-methods")
            .WithTags("Medios de pago")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        paymentMethods.MapGet("/", ListAsync)
            .WithName("ListPaymentMethods")
            .WithSummary("Lista los medios de pago")
            .WithDescription(
                "Cualquier usuario autenticado. Incluye los inactivos. Ordenado por nombre. Paginado: page "
                + "desde 1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        paymentMethods.MapPost("/", CreateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("CreatePaymentMethod")
            .WithSummary("Da de alta un medio de pago")
            .WithDescription(
                "Solo ADMIN. El código se guarda en mayúsculas. Ni el código ni el nombre pueden repetirse.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        paymentMethods.MapPut("/{id:long}", UpdateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("UpdatePaymentMethod")
            .WithSummary("Cambia los datos y el estado de un medio de pago")
            .WithDescription(
                "Solo ADMIN. Reemplaza todos los datos. isActive en false lo desactiva. Requiere la versión "
                + "leída: si el medio cambió desde entonces responde 409, igual que con un código o un nombre "
                + "repetidos. affectsCashBalance no cambia en un medio ya usado en un cobro o una devolución (422).")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<Results<Ok<Page<PaymentMethodResponse>>, ProblemHttpResult>> ListAsync(
        int? page,
        int? pageSize,
        PaymentMethodQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(request.Value, cancellationToken);

        return TypedResults.Ok(new Page<PaymentMethodResponse>(
            [.. result.Items.Select(PaymentMethodResponse.From)], result.Total));
    }

    private static async Task<Results<Created<PaymentMethodResponse>, ProblemHttpResult>> CreateAsync(
        CreatePaymentMethodRequest request,
        CreatePaymentMethod createPaymentMethod,
        CancellationToken cancellationToken)
    {
        var result = await createPaymentMethod.ExecuteAsync(
            request.Code,
            request.Name,
            request.AffectsCashBalance!.Value,
            cancellationToken);

        // Sin Location: no hay consulta de un medio de pago por identificador.
        return result.IsSuccess
            ? TypedResults.Created(
                (string?)null, PaymentMethodResponse.From(PaymentMethodDetails.From(result.Value)))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<PaymentMethodResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdatePaymentMethodRequest request,
        UpdatePaymentMethod updatePaymentMethod,
        CancellationToken cancellationToken)
    {
        var result = await updatePaymentMethod.ExecuteAsync(
            id,
            request.Code,
            request.Name,
            request.AffectsCashBalance!.Value,
            request.IsActive!.Value,
            request.Version,
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(PaymentMethodResponse.From(PaymentMethodDetails.From(result.Value)))
            : result.Error.ToProblem();
    }
}
