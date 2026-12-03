using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Catalog;

internal static class MenuItemEndpoints
{
    private const string GetMenuItemRoute = "GetMenuItem";

    public static void MapMenuItemEndpoints(this IEndpointRouteBuilder routes)
    {
        var menuItems = routes.MapGroup("/menu-items")
            .WithTags("Productos")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        menuItems.MapGet("/", ListAsync)
            .WithName("ListMenuItems")
            .WithSummary("Lista los productos")
            .WithDescription(
                "Cualquier usuario autenticado. Filtros opcionales: categoryId; search, sobre el nombre o el "
                + "SKU sin distinguir mayúsculas; isOffered, true para los que se pueden vender (disponibles "
                + "y de categoría activa) y false para el resto. Sin filtros incluye todos. Ordenado por "
                + "nombre. Paginado: page desde 1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        menuItems.MapGet("/{id:long}", GetAsync)
            .WithName(GetMenuItemRoute)
            .WithSummary("Consulta un producto")
            .WithDescription("Cualquier usuario autenticado, se ofrezca o no.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        menuItems.MapPost("/", CreateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("CreateMenuItem")
            .WithSummary("Da de alta un producto")
            .WithDescription(
                "Solo ADMIN. Se crea disponible. El SKU es opcional y no puede repetirse (409). Una categoría "
                + "inexistente responde 404 y una inactiva 422. El precio se redondea a dos decimales.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        menuItems.MapPut("/{id:long}", UpdateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("UpdateMenuItem")
            .WithSummary("Cambia los datos de un producto")
            .WithDescription(
                "Solo ADMIN. Reemplaza todos los datos salvo la disponibilidad: los opcionales omitidos "
                + "quedan vacíos. Requiere la versión leída: si el producto cambió desde entonces responde "
                + "409, igual que con un SKU repetido. No se puede pasar a una categoría inactiva (422).")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        menuItems.MapPut("/{id:long}/image", SetImageAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .DisableAntiforgery()
            .WithName("SetMenuItemImage")
            .WithSummary("Carga la imagen ilustrativa de un producto")
            .WithDescription(
                "Solo ADMIN. Cuerpo multipart/form-data con el campo file: JPEG, PNG o WebP de hasta 2 MB; el "
                + "tipo se reconoce por el contenido. Reemplaza la imagen anterior. La muestra el catálogo "
                + "público en imageUrl.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        menuItems.MapDelete("/{id:long}/image", RemoveImageAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("RemoveMenuItemImage")
            .WithSummary("Quita la imagen de un producto")
            .WithDescription("Solo ADMIN. Repetirlo no produce cambios.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        menuItems.MapPut("/{id:long}/availability", SetAvailabilityAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("SetMenuItemAvailability")
            .WithSummary("Cambia la disponibilidad de un producto")
            .WithDescription("Solo ADMIN. Repetirlo no produce cambios.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<Page<MenuItemResponse>>, ProblemHttpResult>> ListAsync(
        long? categoryId,
        string? search,
        bool? isOffered,
        int? page,
        int? pageSize,
        MenuItemQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(
            new MenuItemFilter(categoryId, search, isOffered), request.Value, cancellationToken);

        return TypedResults.Ok(new Page<MenuItemResponse>(
            [.. result.Items.Select(MenuItemResponse.From)], result.Total));
    }

    private static async Task<Results<Ok<MenuItemResponse>, ProblemHttpResult>> GetAsync(
        long id,
        MenuItemQueries queries,
        CancellationToken cancellationToken)
    {
        var result = await queries.GetAsync(id, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(MenuItemResponse.From(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<CreatedAtRoute<MenuItemResponse>, ProblemHttpResult>> CreateAsync(
        CreateMenuItemRequest request,
        CreateMenuItem createMenuItem,
        CancellationToken cancellationToken)
    {
        var result = await createMenuItem.ExecuteAsync(
            request.CategoryId!.Value,
            request.Sku,
            request.Name,
            request.Description,
            request.Price!.Value,
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        var item = MenuItemResponse.From(MenuItemDetails.From(result.Value));
        return TypedResults.CreatedAtRoute(item, GetMenuItemRoute, new { id = item.Id });
    }

    private static async Task<Results<Ok<MenuItemResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdateMenuItemRequest request,
        UpdateMenuItem updateMenuItem,
        CancellationToken cancellationToken) =>
        ToResponse(await updateMenuItem.ExecuteAsync(
            id,
            request.CategoryId!.Value,
            request.Sku,
            request.Name,
            request.Description,
            request.Price!.Value,
            request.Version,
            cancellationToken));

    private static async Task<Results<Ok<MenuItemResponse>, ProblemHttpResult>> SetAvailabilityAsync(
        long id,
        MenuItemAvailabilityRequest request,
        SetMenuItemAvailability setAvailability,
        CancellationToken cancellationToken) =>
        ToResponse(await setAvailability.ExecuteAsync(id, request.IsAvailable!.Value, cancellationToken));

    private static async Task<Results<Ok<MenuItemResponse>, ProblemHttpResult>> SetImageAsync(
        long id,
        IFormFile? file,
        MenuItemImages images,
        CancellationToken cancellationToken)
    {
        // Más de 2 MB no se lee: se descarta por el tamaño declarado.
        if (file is null or { Length: 0 } or { Length: > MenuItemImages.MaxBytes })
        {
            return CatalogErrors.InvalidMenuItemImage.ToProblem();
        }

        await using var stream = file.OpenReadStream();
        using var buffer = new MemoryStream((int)file.Length);
        await stream.CopyToAsync(buffer, cancellationToken);

        return ToResponse(await images.SetAsync(id, buffer.ToArray(), cancellationToken));
    }

    private static async Task<Results<Ok<MenuItemResponse>, ProblemHttpResult>> RemoveImageAsync(
        long id,
        MenuItemImages images,
        CancellationToken cancellationToken) =>
        ToResponse(await images.RemoveAsync(id, cancellationToken));

    private static Results<Ok<MenuItemResponse>, ProblemHttpResult> ToResponse(Result<MenuItemListing> result) =>
        result.IsSuccess
            ? TypedResults.Ok(MenuItemResponse.From(MenuItemDetails.From(result.Value)))
            : result.Error.ToProblem();
}
