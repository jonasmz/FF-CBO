using BuenaOnda.Api.Common;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Sales;

internal static class SaleEndpoints
{
    private const string GetSaleRoute = "GetSale";

    public static void MapSaleEndpoints(this IEndpointRouteBuilder routes)
    {
        // Cualquier rol opera las ventas.
        var sales = routes.MapGroup("/sales")
            .WithTags("Ventas")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        sales.MapGet("/{id:long}", GetAsync)
            .WithName(GetSaleRoute)
            .WithSummary("Consulta una venta")
            .WithDescription("ADMIN o CASHIER. Incluye las líneas y los totales.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        sales.MapPost("/", OpenAsync)
            .WithName("OpenSale")
            .WithSummary("Abre una venta")
            .WithDescription(
                "ADMIN o CASHIER. TABLE exige tableId y DIRECT no lo admite (400). La mesa debe estar activa y "
                + "el empleado, opcional, también (422); si no existen responde 404. Una mesa con una venta "
                + "abierta responde 409.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapPut("/{id:long}", UpdateAsync)
            .WithName("UpdateSale")
            .WithSummary("Cambia el empleado y las observaciones de una venta")
            .WithDescription(
                "ADMIN o CASHIER y solo en OPEN (409). Reemplaza ambos datos: sin employeeId, la venta queda sin "
                + "empleado. Requiere la versión leída: si la venta cambió desde entonces responde 409. Un "
                + "empleado inactivo no se puede asignar (422).")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapPost("/{id:long}/items", AddItemAsync)
            .WithName("AddSaleItem")
            .WithSummary("Agrega una línea a una venta")
            .WithDescription(
                "ADMIN o CASHIER y solo en OPEN (409). Copia el nombre y el precio actuales del producto, que "
                + "debe estar disponible y en una categoría activa (422). La cantidad se redondea a tres "
                + "decimales y el total de línea, a dos. Repetir un producto crea otra línea. Devuelve la venta.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapPut("/{id:long}/items/{itemId:long}", ChangeItemAsync)
            .WithName("UpdateSaleItem")
            .WithSummary("Cambia una línea de una venta")
            .WithDescription(
                "ADMIN o CASHIER y solo en OPEN (409). Reemplaza la cantidad y las observaciones; el precio no "
                + "cambia. Requiere la versión leída de la venta: si cambió desde entonces responde 409. "
                + "Devuelve la venta.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapDelete("/{id:long}/items/{itemId:long}", RemoveItemAsync)
            .WithName("RemoveSaleItem")
            .WithSummary("Quita una línea de una venta")
            .WithDescription("ADMIN o CASHIER y solo en OPEN (409). Devuelve la venta.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        routes.MapGroup("/tables")
            .WithTags("Mesas")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .MapGet("/occupancy", ListTableOccupancyAsync)
            .WithName("ListTableOccupancy")
            .WithSummary("Consulta la ocupación de las mesas")
            .WithDescription(
                "ADMIN o CASHIER. Mesas activas, y las inactivas que aún tienen una venta abierta, ordenadas por "
                + "número. Una mesa está ocupada si tiene una venta abierta. Paginado: page desde 1; pageSize "
                + "20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> GetAsync(
        long id,
        SaleQueries queries,
        CancellationToken cancellationToken) =>
        ToResponse(await queries.GetAsync(id, cancellationToken));

    private static async Task<Results<CreatedAtRoute<SaleResponse>, ProblemHttpResult>> OpenAsync(
        OpenSaleRequest request,
        OpenSale openSale,
        CancellationToken cancellationToken)
    {
        var result = await openSale.ExecuteAsync(
            request.SaleType!.Value,
            request.TableId,
            request.EmployeeId,
            request.Notes,
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        var sale = SaleResponse.From(result.Value);
        return TypedResults.CreatedAtRoute(sale, GetSaleRoute, new { id = sale.Id });
    }

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdateSaleRequest request,
        UpdateSale updateSale,
        CancellationToken cancellationToken) =>
        ToResponse(await updateSale.ExecuteAsync(
            id, request.EmployeeId, request.Notes, request.Version, cancellationToken));

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> AddItemAsync(
        long id,
        AddSaleItemRequest request,
        SaleItemOperations operations,
        CancellationToken cancellationToken) =>
        ToResponse(await operations.AddAsync(
            id, request.MenuItemId!.Value, request.Quantity!.Value, request.Notes, cancellationToken));

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> ChangeItemAsync(
        long id,
        long itemId,
        UpdateSaleItemRequest request,
        SaleItemOperations operations,
        CancellationToken cancellationToken) =>
        ToResponse(await operations.ChangeAsync(
            id, itemId, request.Quantity!.Value, request.Notes, request.Version, cancellationToken));

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> RemoveItemAsync(
        long id,
        long itemId,
        SaleItemOperations operations,
        CancellationToken cancellationToken) =>
        ToResponse(await operations.RemoveAsync(id, itemId, cancellationToken));

    private static async Task<Results<Ok<Page<TableOccupancyResponse>>, ProblemHttpResult>>
        ListTableOccupancyAsync(
            int? page,
            int? pageSize,
            SaleQueries queries,
            CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListTableOccupancyAsync(request.Value, cancellationToken);

        return TypedResults.Ok(new Page<TableOccupancyResponse>(
            [.. result.Items.Select(TableOccupancyResponse.From)], result.Total));
    }

    private static Results<Ok<SaleResponse>, ProblemHttpResult> ToResponse(Result<SaleDetails> result) =>
        result.IsSuccess
            ? TypedResults.Ok(SaleResponse.From(result.Value))
            : result.Error.ToProblem();
}
