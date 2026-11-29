using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Sales;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Sales;

internal static class DiscountEndpoints
{
    public static void MapDiscountEndpoints(this IEndpointRouteBuilder routes)
    {
        var discounts = routes.MapGroup("/discounts")
            .WithTags("Descuentos")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        discounts.MapGet("/", ListAsync)
            .WithName("ListDiscounts")
            .WithSummary("Lista los descuentos")
            .WithDescription(
                "Cualquier usuario autenticado. Incluye los inactivos y los no vigentes. Ordenado por nombre. "
                + "Paginado: page desde 1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        discounts.MapPost("/", CreateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("CreateDiscount")
            .WithSummary("Da de alta un descuento")
            .WithDescription(
                "Solo ADMIN. PERCENTAGE exige un valor mayor que 0 y menor que 100; FIXED_AMOUNT, mayor que 0. "
                + "Las fechas son opcionales e inclusivas.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden);

        discounts.MapPut("/{id:long}", UpdateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("UpdateDiscount")
            .WithSummary("Cambia los datos y el estado de un descuento")
            .WithDescription(
                "Solo ADMIN. Reemplaza todos los datos. isActive en false lo desactiva. Requiere la versión "
                + "leída: si el descuento cambió desde entonces responde 409. Las ventas abiertas que lo tienen "
                + "toman el valor nuevo la próxima vez que cambien sus líneas o descuentos.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<Page<DiscountResponse>>, ProblemHttpResult>> ListAsync(
        int? page,
        int? pageSize,
        DiscountQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(request.Value, cancellationToken);

        return TypedResults.Ok(new Page<DiscountResponse>(
            [.. result.Items.Select(DiscountResponse.From)], result.Total));
    }

    private static async Task<Results<Created<DiscountResponse>, ProblemHttpResult>> CreateAsync(
        CreateDiscountRequest request,
        CreateDiscount createDiscount,
        CancellationToken cancellationToken)
    {
        var result = await createDiscount.ExecuteAsync(
            request.Name,
            request.DiscountType!.Value,
            request.Value!.Value,
            request.StartDate,
            request.EndDate,
            cancellationToken);

        // Sin Location: no hay consulta de un descuento por identificador.
        return result.IsSuccess
            ? TypedResults.Created((string?)null, DiscountResponse.From(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<DiscountResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdateDiscountRequest request,
        UpdateDiscount updateDiscount,
        CancellationToken cancellationToken)
    {
        var result = await updateDiscount.ExecuteAsync(
            id,
            request.Name,
            request.DiscountType!.Value,
            request.Value!.Value,
            request.StartDate,
            request.EndDate,
            request.IsActive!.Value,
            request.Version,
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(DiscountResponse.From(result.Value))
            : result.Error.ToProblem();
    }
}
