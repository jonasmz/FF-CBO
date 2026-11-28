using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Catalog;

internal static class DiningTableEndpoints
{
    public static void MapDiningTableEndpoints(this IEndpointRouteBuilder routes)
    {
        var tables = routes.MapGroup("/tables")
            .WithTags("Mesas")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        tables.MapGet("/", ListAsync)
            .WithName("ListTables")
            .WithSummary("Lista las mesas")
            .WithDescription(
                "Cualquier usuario autenticado. Incluye las inactivas. Ordenado por número. Paginado: page "
                + "desde 1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        tables.MapPost("/", CreateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("CreateTable")
            .WithSummary("Da de alta una mesa")
            .WithDescription("Solo ADMIN. Se crea activa. El número no puede repetirse.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        tables.MapPut("/{id:long}", UpdateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("UpdateTable")
            .WithSummary("Cambia los datos y el estado de una mesa")
            .WithDescription(
                "Solo ADMIN. Reemplaza todos los datos: el nombre omitido queda vacío. isActive en false la "
                + "desactiva. Requiere la versión leída: si la mesa cambió desde entonces responde 409, igual "
                + "que con un número repetido.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<Page<DiningTableResponse>>, ProblemHttpResult>> ListAsync(
        int? page,
        int? pageSize,
        DiningTableQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(request.Value, cancellationToken);

        return TypedResults.Ok(new Page<DiningTableResponse>(
            [.. result.Items.Select(DiningTableResponse.From)], result.Total));
    }

    private static async Task<Results<Created<DiningTableResponse>, ProblemHttpResult>> CreateAsync(
        CreateDiningTableRequest request,
        CreateDiningTable createTable,
        CancellationToken cancellationToken)
    {
        var result = await createTable.ExecuteAsync(
            request.TableNumber!.Value, request.Name, request.Capacity!.Value, cancellationToken);

        // Sin Location: no hay consulta de una mesa por identificador.
        return result.IsSuccess
            ? TypedResults.Created((string?)null, DiningTableResponse.From(DiningTableDetails.From(result.Value)))
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<DiningTableResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdateDiningTableRequest request,
        UpdateDiningTable updateTable,
        CancellationToken cancellationToken)
    {
        var result = await updateTable.ExecuteAsync(
            id,
            request.TableNumber!.Value,
            request.Name,
            request.Capacity!.Value,
            request.IsActive!.Value,
            request.Version,
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(DiningTableResponse.From(DiningTableDetails.From(result.Value)))
            : result.Error.ToProblem();
    }
}
