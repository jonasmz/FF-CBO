using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Purchasing;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Purchasing;

internal static class SupplierEndpoints
{
    public static void MapSupplierEndpoints(this IEndpointRouteBuilder routes)
    {
        var suppliers = routes.MapGroup("/suppliers")
            .WithTags("Proveedores")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        suppliers.MapGet("/", ListAsync)
            .WithName("ListSuppliers")
            .WithSummary("Lista los proveedores")
            .WithDescription(
                "Solo ADMIN. Incluye los inactivos. Ordenado por nombre. Paginado: page desde 1; pageSize 20 "
                + "por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        suppliers.MapPost("/", CreateAsync)
            .WithName("CreateSupplier")
            .WithSummary("Da de alta un proveedor")
            .WithDescription("Solo ADMIN. Se crea activo. Solo el nombre es obligatorio.")
            .ProducesValidationProblem();

        suppliers.MapPut("/{id:long}", UpdateAsync)
            .WithName("UpdateSupplier")
            .WithSummary("Cambia los datos y el estado de un proveedor")
            .WithDescription(
                "Solo ADMIN. Reemplaza todos los datos: los opcionales omitidos quedan vacíos. isActive en "
                + "false lo desactiva. Requiere la versión leída: si el proveedor cambió desde entonces "
                + "responde 409.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<Page<SupplierResponse>>, ProblemHttpResult>> ListAsync(
        int? page,
        int? pageSize,
        SupplierQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(request.Value, cancellationToken);

        return TypedResults.Ok(new Page<SupplierResponse>(
            [.. result.Items.Select(SupplierResponse.From)], result.Total));
    }

    private static async Task<Results<Created<SupplierResponse>, ProblemHttpResult>> CreateAsync(
        CreateSupplierRequest request,
        CreateSupplier createSupplier,
        CancellationToken cancellationToken)
    {
        var result = await createSupplier.ExecuteAsync(
            request.Name,
            request.ContactName,
            request.Phone,
            request.Email,
            request.Address,
            cancellationToken);

        // Sin Location: no hay consulta de un proveedor por identificador.
        return result.IsSuccess
            ? TypedResults.Created((string?)null, SupplierResponse.From(SupplierDetails.From(result.Value)))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<SupplierResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdateSupplierRequest request,
        UpdateSupplier updateSupplier,
        CancellationToken cancellationToken)
    {
        var result = await updateSupplier.ExecuteAsync(
            id,
            request.Name,
            request.ContactName,
            request.Phone,
            request.Email,
            request.Address,
            request.IsActive!.Value,
            request.Version,
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(SupplierResponse.From(SupplierDetails.From(result.Value)))
            : result.Error.ToProblem();
    }
}
