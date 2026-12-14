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

        group.MapGet("/combos", ListCombosAsync)
            .WithName("ListPublicCombos")
            .WithSummary("Lista los combos que se ofrecen")
            .WithDescription(
                "Sin autenticación. Solo combos activos con todos sus productos ofrecidos, ordenados por nombre, "
                + "con su precio de lista y su precio final.");

        group.MapGet("/combos/{id:long}/image", GetComboImageAsync)
            .WithName("GetPublicComboImage")
            .WithSummary("Imagen de un combo")
            .WithDescription("Sin autenticación. La URL incluye la versión (v): se puede guardar en caché por un año.")
            .Produces(StatusCodes.Status200OK, contentType: "image/jpeg")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/menu-items/{id:long}/image", GetImageAsync)
            .WithName("GetPublicMenuItemImage")
            .WithSummary("Imagen ilustrativa de un producto")
            .WithDescription(
                "Sin autenticación. La URL incluye la versión (v): la respuesta se puede guardar en caché por "
                + "un año.")
            .Produces(StatusCodes.Status200OK, contentType: "image/jpeg")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/menu-items", ListItemsAsync)
            .WithName("ListPublicMenuItems")
            .WithSummary("Lista los productos que se ofrecen")
            .WithDescription(
                "Sin autenticación. Solo productos disponibles de categoría activa. Filtros opcionales: "
                + "categoryId y search, sobre el nombre sin distinguir mayúsculas. Ordenado por nombre. "
                + "Paginado: page desde 1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> GetImageAsync(
        long id,
        PublicMenuQueries queries,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var image = await queries.FindImageAsync(id, cancellationToken);

        return image is null
            ? BuenaOnda.Domain.Catalog.CatalogErrors.MenuItemImageNotFound.ToProblem()
            : ImageFile(image, context);
    }

    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> GetComboImageAsync(
        long id,
        PublicMenuQueries queries,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var image = await queries.FindComboImageAsync(id, cancellationToken);

        return image is null
            ? BuenaOnda.Domain.Catalog.CatalogErrors.ComboImageNotFound.ToProblem()
            : ImageFile(image, context);
    }

    private static FileContentHttpResult ImageFile(MenuItemImage image, HttpContext context)
    {
        context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";

        return TypedResults.File(image.Content, image.ContentType);
    }

    private static async Task<Ok<IReadOnlyList<PublicCategory>>> ListCategoriesAsync(
        PublicMenuQueries queries,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await queries.ListCategoriesAsync(cancellationToken));

    private static async Task<Ok<IReadOnlyList<PublicComboResponse>>> ListCombosAsync(
        PublicMenuQueries queries,
        CancellationToken cancellationToken)
    {
        var combos = await queries.ListCombosAsync(cancellationToken);

        return TypedResults.Ok<IReadOnlyList<PublicComboResponse>>([.. combos.Select(PublicComboResponse.From)]);
    }

    private static async Task<Results<Ok<Page<PublicMenuItemResponse>>, ProblemHttpResult>> ListItemsAsync(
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

        var items = await queries.ListItemsAsync(
            categoryId, string.IsNullOrWhiteSpace(search) ? null : search.Trim(), request.Value, cancellationToken);

        return TypedResults.Ok(new Page<PublicMenuItemResponse>(
            [.. items.Items.Select(PublicMenuItemResponse.From)], items.Total));
    }
}
