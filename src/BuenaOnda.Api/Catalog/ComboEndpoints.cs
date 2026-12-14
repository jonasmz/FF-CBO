using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Catalog;

internal static class ComboEndpoints
{
    private const string GetComboRoute = "GetCombo";

    public static void MapComboEndpoints(this IEndpointRouteBuilder routes)
    {
        var combos = routes.MapGroup("/combos")
            .WithTags("Combos")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        combos.MapGet("/", ListAsync)
            .WithName("ListCombos")
            .WithSummary("Lista los combos")
            .WithDescription(
                "Cualquier usuario autenticado. Incluye precio de lista, descuento y precio final con los "
                + "precios actuales, y si se ofrece (activo y con todos sus productos ofrecidos). offeredOnly=true "
                + "devuelve solo los que se ofrecen. Ordenado por nombre. Paginado: page desde 1; pageSize 20 "
                + "por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        combos.MapGet("/{id:long}", GetAsync)
            .WithName(GetComboRoute)
            .WithSummary("Consulta un combo")
            .WithDescription("Cualquier usuario autenticado, se ofrezca o no.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        combos.MapPost("/", CreateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("CreateCombo")
            .WithSummary("Da de alta un combo")
            .WithDescription(
                "Solo ADMIN. Se crea activo. Lleva al menos dos unidades en total (422 combos.too_few_items) y "
                + "un producto no se repite (422 combos.duplicate_item). PERCENTAGE exige un valor menor que "
                + "100; FIXED_AMOUNT, menor que el precio de lista (422 combos.discount_exceeds_price). Un "
                + "producto inexistente responde 404; se aceptan productos que no se ofrecen.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        combos.MapPut("/{id:long}", UpdateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("UpdateCombo")
            .WithSummary("Cambia los datos, los productos y el estado de un combo")
            .WithDescription(
                "Solo ADMIN. Reemplaza todo, con las mismas reglas que el alta. isActive en false lo "
                + "desactiva. Requiere la versión leída: si el combo cambió desde entonces responde 409.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        combos.MapPut("/{id:long}/image", SetImageAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .DisableAntiforgery()
            .WithName("SetComboImage")
            .WithSummary("Carga la imagen de un combo")
            .WithDescription(
                "Solo ADMIN. Cuerpo multipart/form-data con el campo file: JPEG, PNG o WebP de hasta 2 MB; el "
                + "tipo se reconoce por el contenido. Reemplaza la imagen anterior. La muestra el catálogo "
                + "público en imageUrl.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        combos.MapDelete("/{id:long}/image", RemoveImageAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("RemoveComboImage")
            .WithSummary("Quita la imagen de un combo")
            .WithDescription("Solo ADMIN. Repetirlo no produce cambios.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<ComboResponse>, ProblemHttpResult>> SetImageAsync(
        long id,
        IFormFile? file,
        ComboImages images,
        CancellationToken cancellationToken)
    {
        // Más de 2 MB no se lee: se descarta por el tamaño declarado.
        if (file is null or { Length: 0 } or { Length: > MenuItemImages.MaxBytes })
        {
            return CatalogErrors.InvalidComboImage.ToProblem();
        }

        await using var stream = file.OpenReadStream();
        using var buffer = new MemoryStream((int)file.Length);
        await stream.CopyToAsync(buffer, cancellationToken);

        return ToResponse(await images.SetAsync(id, buffer.ToArray(), cancellationToken));
    }

    private static async Task<Results<Ok<ComboResponse>, ProblemHttpResult>> RemoveImageAsync(
        long id,
        ComboImages images,
        CancellationToken cancellationToken) =>
        ToResponse(await images.RemoveAsync(id, cancellationToken));

    private static Results<Ok<ComboResponse>, ProblemHttpResult> ToResponse(Result<ComboDetails> result) =>
        result.IsSuccess
            ? TypedResults.Ok(ComboResponse.From(result.Value))
            : result.Error.ToProblem();

    private static async Task<Results<Ok<Page<ComboResponse>>, ProblemHttpResult>> ListAsync(
        bool? offeredOnly,
        int? page,
        int? pageSize,
        ComboQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(offeredOnly ?? false, request.Value, cancellationToken);

        return TypedResults.Ok(new Page<ComboResponse>(
            [.. result.Items.Select(ComboResponse.From)], result.Total));
    }

    private static async Task<Results<Ok<ComboResponse>, ProblemHttpResult>> GetAsync(
        long id,
        ComboQueries queries,
        CancellationToken cancellationToken)
    {
        var result = await queries.GetAsync(id, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(ComboResponse.From(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<CreatedAtRoute<ComboResponse>, ProblemHttpResult>> CreateAsync(
        CreateComboRequest request,
        CreateCombo createCombo,
        CancellationToken cancellationToken)
    {
        var result = await createCombo.ExecuteAsync(
            request.Name,
            request.Description,
            request.DiscountType!.Value,
            request.DiscountValue!.Value,
            request.Lines(),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        return TypedResults.CreatedAtRoute(
            ComboResponse.From(result.Value), GetComboRoute, new { id = result.Value.Id });
    }

    private static async Task<Results<Ok<ComboResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdateComboRequest request,
        UpdateCombo updateCombo,
        CancellationToken cancellationToken)
    {
        var result = await updateCombo.ExecuteAsync(
            id,
            request.Name,
            request.Description,
            request.DiscountType!.Value,
            request.DiscountValue!.Value,
            request.Lines(),
            request.IsActive!.Value,
            request.Version,
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(ComboResponse.From(result.Value))
            : result.Error.ToProblem();
    }
}
