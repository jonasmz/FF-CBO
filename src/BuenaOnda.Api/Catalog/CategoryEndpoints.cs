using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Catalog;

internal static class CategoryEndpoints
{
    public static void MapCategoryEndpoints(this IEndpointRouteBuilder routes)
    {
        var categories = routes.MapGroup("/categories")
            .WithTags("Categorías")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        categories.MapGet("/", ListAsync)
            .WithName("ListCategories")
            .WithSummary("Lista las categorías")
            .WithDescription(
                "Cualquier usuario autenticado. Incluye las inactivas. Ordenado por nombre. Paginado: page "
                + "desde 1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        categories.MapPost("/", CreateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("CreateCategory")
            .WithSummary("Da de alta una categoría")
            .WithDescription("Solo ADMIN. El nombre no puede repetirse, sin distinguir mayúsculas.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        categories.MapPut("/{id:long}", UpdateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("UpdateCategory")
            .WithSummary("Cambia los datos y el estado de una categoría")
            .WithDescription(
                "Solo ADMIN. Reemplaza todos los datos: la descripción omitida queda vacía. isActive en false "
                + "la desactiva. Requiere la versión leída: si la categoría cambió desde entonces responde "
                + "409, igual que con un nombre repetido.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<Page<CategoryResponse>>, ProblemHttpResult>> ListAsync(
        int? page,
        int? pageSize,
        CategoryQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(request.Value, cancellationToken);

        return TypedResults.Ok(new Page<CategoryResponse>(
            [.. result.Items.Select(CategoryResponse.From)], result.Total));
    }

    private static async Task<Results<Created<CategoryResponse>, ProblemHttpResult>> CreateAsync(
        CreateCategoryRequest request,
        CreateCategory createCategory,
        CancellationToken cancellationToken)
    {
        var result = await createCategory.ExecuteAsync(request.Name, request.Description, cancellationToken);

        // Sin Location: no hay consulta de una categoría por identificador.
        return result.IsSuccess
            ? TypedResults.Created((string?)null, CategoryResponse.From(CategoryDetails.From(result.Value)))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<CategoryResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdateCategoryRequest request,
        UpdateCategory updateCategory,
        CancellationToken cancellationToken)
    {
        var result = await updateCategory.ExecuteAsync(
            id,
            request.Name,
            request.Description,
            request.IsActive!.Value,
            request.Version,
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(CategoryResponse.From(CategoryDetails.From(result.Value)))
            : result.Error.ToProblem();
    }
}
