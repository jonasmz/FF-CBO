using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Public;

/// <summary>
/// Catálogo público de solo lectura. La API no recibe ni gestiona pedidos de clientes: el carrito vive en el
/// navegador.
/// </summary>
internal static class PublicMenuEndpoints
{
    public static void MapPublicMenuEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/public")
            .WithTags("Catálogo público")
            .AllowAnonymous()
            .RequireRateLimiting(SecurityRegistration.PublicRateLimitPolicy)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapGet("/categories", ListCategoriesAsync)
            .WithName("ListPublicCategories")
            .WithSummary("Lista las categorías activas")
            .WithDescription("Sin autenticación. Solo categorías activas, ordenadas por nombre.");

        group.MapGet("/menu-items", ListItemsAsync)
            .WithName("ListPublicMenuItems")
            .WithSummary("Lista los productos que se ofrecen")
            .WithDescription(
                "Sin autenticación. Solo productos disponibles de categoría activa. Filtros opcionales: "
                + "categoryId y search, sobre el nombre sin distinguir mayúsculas. Ordenado por nombre. "
                + "Paginado: page desde 1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static async Task<Ok<IReadOnlyList<PublicCategory>>> ListCategoriesAsync(
        PublicMenuQueries queries,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await queries.ListCategoriesAsync(cancellationToken));

    private static async Task<Results<Ok<Page<PublicMenuItem>>, ProblemHttpResult>> ListItemsAsync(
        long? categoryId,
        string? search,
        int? page,
        int? pageSize,
        PublicMenuQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        return TypedResults.Ok(await queries.ListItemsAsync(
            categoryId, string.IsNullOrWhiteSpace(search) ? null : search.Trim(), request.Value, cancellationToken));
    }
}
