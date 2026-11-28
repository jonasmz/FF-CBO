using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Inventory;

internal static class RecipeEndpoints
{
    public static void MapRecipeEndpoints(this IEndpointRouteBuilder routes)
    {
        var recipe = routes.MapGroup("/menu-items/{id:long}/recipe")
            .WithTags("Recetas")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        recipe.MapGet("/", GetAsync)
            .WithName("GetRecipe")
            .WithSummary("Consulta la receta de un producto")
            .WithDescription(
                "Solo ADMIN. Ordenada por ingrediente. Un producto sin receta devuelve items vacío: no "
                + "consume stock.");

        recipe.MapPut("/", SetAsync)
            .WithName("SetRecipe")
            .WithSummary("Reemplaza la receta de un producto")
            .WithDescription(
                "Solo ADMIN. Reemplaza la receta completa; items vacío la quita. No se repiten ingredientes y "
                + "cada cantidad, en la unidad base, es mayor que 0 y se redondea a cuatro decimales. Un "
                + "producto o ingrediente inexistente responde 404; un ingrediente inactivo, 422. Repetir la "
                + "receta actual no produce cambios.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<Results<Ok<RecipeResponse>, ProblemHttpResult>> GetAsync(
        long id,
        RecipeQueries queries,
        CancellationToken cancellationToken) =>
        ToResponse(await queries.GetAsync(id, cancellationToken));

    private static async Task<Results<Ok<RecipeResponse>, ProblemHttpResult>> SetAsync(
        long id,
        SetRecipeRequest request,
        SetRecipe setRecipe,
        CancellationToken cancellationToken) =>
        ToResponse(await setRecipe.ExecuteAsync(
            id,
            [
                .. request.Items.Select(item =>
                    new RecipeItemDetails(item.IngredientId!.Value, item.QuantityRequired!.Value)),
            ],
            cancellationToken));

    private static Results<Ok<RecipeResponse>, ProblemHttpResult> ToResponse(Result<RecipeDetails> result) =>
        result.IsSuccess
            ? TypedResults.Ok(RecipeResponse.From(result.Value))
            : result.Error.ToProblem();
}
