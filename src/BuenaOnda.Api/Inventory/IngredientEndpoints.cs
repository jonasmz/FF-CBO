using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Inventory;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Inventory;

internal static class IngredientEndpoints
{
    private const string GetIngredientRoute = "GetIngredient";

    public static void MapIngredientEndpoints(this IEndpointRouteBuilder routes)
    {
        var ingredients = routes.MapGroup("/ingredients")
            .WithTags("Ingredientes")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        ingredients.MapGet("/", ListAsync)
            .WithName("ListIngredients")
            .WithSummary("Lista los ingredientes")
            .WithDescription(
                "Solo ADMIN. Incluye los inactivos. Ordenado por nombre. Paginado: page desde 1; pageSize 20 "
                + "por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        ingredients.MapGet("/{id:long}", GetAsync)
            .WithName(GetIngredientRoute)
            .WithSummary("Consulta un ingrediente")
            .WithDescription("Solo ADMIN.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        ingredients.MapPost("/", CreateAsync)
            .WithName("CreateIngredient")
            .WithSummary("Da de alta un ingrediente")
            .WithDescription(
                "Solo ADMIN. Se crea activo y con stock 0. El nombre no puede repetirse, sin distinguir "
                + "mayúsculas. El costo unitario se redondea a cuatro decimales.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        ingredients.MapPut("/{id:long}", UpdateAsync)
            .WithName("UpdateIngredient")
            .WithSummary("Cambia los datos y el estado de un ingrediente")
            .WithDescription(
                "Solo ADMIN. Reemplaza el nombre, la unidad base, el costo y el estado; el saldo no se puede "
                + "editar. isActive en false lo desactiva. Con movimientos de stock o en una receta, la "
                + "unidad base no cambia (422). Requiere la versión leída: si el ingrediente cambió desde entonces, también por un "
                + "movimiento, responde 409, igual que con un nombre repetido.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<Results<Ok<Page<IngredientResponse>>, ProblemHttpResult>> ListAsync(
        int? page,
        int? pageSize,
        IngredientQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(request.Value, cancellationToken);

        return TypedResults.Ok(new Page<IngredientResponse>(
            [.. result.Items.Select(IngredientResponse.From)], result.Total));
    }

    private static async Task<Results<Ok<IngredientResponse>, ProblemHttpResult>> GetAsync(
        long id,
        IngredientQueries queries,
        CancellationToken cancellationToken)
    {
        var result = await queries.GetAsync(id, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(IngredientResponse.From(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<CreatedAtRoute<IngredientResponse>, ProblemHttpResult>> CreateAsync(
        CreateIngredientRequest request,
        CreateIngredient createIngredient,
        CancellationToken cancellationToken)
    {
        var result = await createIngredient.ExecuteAsync(
            request.Name, request.BaseUnit, request.UnitPrice!.Value, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        var ingredient = IngredientResponse.From(IngredientDetails.From(result.Value));
        return TypedResults.CreatedAtRoute(ingredient, GetIngredientRoute, new { id = ingredient.Id });
    }

    private static async Task<Results<Ok<IngredientResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdateIngredientRequest request,
        UpdateIngredient updateIngredient,
        CancellationToken cancellationToken)
    {
        var result = await updateIngredient.ExecuteAsync(
            id,
            request.Name,
            request.BaseUnit,
            request.UnitPrice!.Value,
            request.IsActive!.Value,
            request.Version,
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(IngredientResponse.From(IngredientDetails.From(result.Value)))
            : result.Error.ToProblem();
    }
}
