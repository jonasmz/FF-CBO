using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Purchasing;
using BuenaOnda.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Purchasing;

internal static class PurchaseOrderEndpoints
{
    private const string GetPurchaseOrderRoute = "GetPurchaseOrder";

    public static void MapPurchaseOrderEndpoints(this IEndpointRouteBuilder routes)
    {
        var orders = routes.MapGroup("/purchase-orders")
            .WithTags("Órdenes de compra")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        orders.MapGet("/", ListAsync)
            .WithName("ListPurchaseOrders")
            .WithSummary("Lista las órdenes de compra")
            .WithDescription(
                "Solo ADMIN. Sin las líneas. De la fecha más reciente a la más antigua. Paginado: page desde "
                + "1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        orders.MapGet("/{id:long}", GetAsync)
            .WithName(GetPurchaseOrderRoute)
            .WithSummary("Consulta una orden de compra")
            .WithDescription("Solo ADMIN. Incluye las líneas.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        orders.MapPost("/", CreateAsync)
            .WithName("CreatePurchaseOrder")
            .WithSummary("Crea una orden de compra")
            .WithDescription(
                "Solo ADMIN. Se crea en DRAFT; items puede estar vacío. Sin orderDate, toma la fecha de hoy "
                + "en el restaurante. Cantidades y precios, en la unidad base, se redondean a cuatro "
                + "decimales; cada total de línea, a dos. Un proveedor o ingrediente inexistente responde "
                + "404; un número repetido, 409; un ingrediente inactivo, 422.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        orders.MapPut("/{id:long}", UpdateAsync)
            .WithName("UpdatePurchaseOrder")
            .WithSummary("Reemplaza la cabecera y las líneas de una orden")
            .WithDescription(
                "Solo ADMIN y solo en DRAFT (409 en otro estado). Reemplaza todos los datos y las líneas, que "
                + "reciben identificadores nuevos. Requiere la versión leída: si la orden cambió desde "
                + "entonces responde 409.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        orders.MapPost("/{id:long}/order", OrderAsync)
            .WithName("OrderPurchaseOrder")
            .WithSummary("Marca una orden como pedida")
            .WithDescription(
                "Solo ADMIN. De DRAFT a ORDERED (409 desde otro estado). Necesita al menos una línea, un "
                + "proveedor activo e ingredientes activos (422).")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        orders.MapPost("/{id:long}/receive", ReceiveAsync)
            .WithName("ReceivePurchaseOrder")
            .WithSummary("Recibe una orden de compra")
            .WithDescription(
                "Solo ADMIN. De ORDERED a RECEIVED, completa y una sola vez (409 desde otro estado). Cada "
                + "línea ingresa stock con un movimiento PURCHASE y actualiza el costo del ingrediente, aunque "
                + "se haya desactivado después de pedirlo. Si una línea falla no se recibe ninguna (422). Una "
                + "recepción errónea se corrige con un ajuste.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        orders.MapPost("/{id:long}/cancel", CancelAsync)
            .WithName("CancelPurchaseOrder")
            .WithSummary("Cancela una orden de compra")
            .WithDescription("Solo ADMIN. De DRAFT u ORDERED a CANCELLED (409 desde otro estado).")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<Page<PurchaseOrderSummaryResponse>>, ProblemHttpResult>> ListAsync(
        int? page,
        int? pageSize,
        PurchaseOrderQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(request.Value, cancellationToken);

        return TypedResults.Ok(new Page<PurchaseOrderSummaryResponse>(
            [.. result.Items.Select(PurchaseOrderSummaryResponse.From)], result.Total));
    }

    private static async Task<Results<Ok<PurchaseOrderResponse>, ProblemHttpResult>> GetAsync(
        long id,
        PurchaseOrderQueries queries,
        CancellationToken cancellationToken) =>
        ToResponse(await queries.GetAsync(id, cancellationToken));

    private static async Task<Results<CreatedAtRoute<PurchaseOrderResponse>, ProblemHttpResult>> CreateAsync(
        CreatePurchaseOrderRequest request,
        CreatePurchaseOrder createOrder,
        CancellationToken cancellationToken)
    {
        var result = await createOrder.ExecuteAsync(
            request.SupplierId!.Value,
            request.OrderNumber,
            request.OrderDate,
            request.Notes,
            ToLines(request.Items),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        var order = PurchaseOrderResponse.From(result.Value);
        return TypedResults.CreatedAtRoute(order, GetPurchaseOrderRoute, new { id = order.Id });
    }

    private static async Task<Results<Ok<PurchaseOrderResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdatePurchaseOrderRequest request,
        UpdatePurchaseOrder updateOrder,
        CancellationToken cancellationToken) =>
        ToResponse(await updateOrder.ExecuteAsync(
            id,
            request.SupplierId!.Value,
            request.OrderNumber,
            request.OrderDate!.Value,
            request.Notes,
            ToLines(request.Items),
            request.Version,
            cancellationToken));

    private static async Task<Results<Ok<PurchaseOrderResponse>, ProblemHttpResult>> OrderAsync(
        long id,
        PurchaseOrderTransitions transitions,
        CancellationToken cancellationToken) =>
        ToResponse(await transitions.OrderAsync(id, cancellationToken));

    private static async Task<Results<Ok<PurchaseOrderResponse>, ProblemHttpResult>> ReceiveAsync(
        long id,
        ReceivePurchaseOrder receiveOrder,
        CancellationToken cancellationToken) =>
        ToResponse(await receiveOrder.ExecuteAsync(id, cancellationToken));

    private static async Task<Results<Ok<PurchaseOrderResponse>, ProblemHttpResult>> CancelAsync(
        long id,
        PurchaseOrderTransitions transitions,
        CancellationToken cancellationToken) =>
        ToResponse(await transitions.CancelAsync(id, cancellationToken));

    private static PurchaseLineData[] ToLines(IReadOnlyList<PurchaseOrderItemRequest> items) =>
    [
        .. items.Select(item => new PurchaseLineData(
            item.IngredientId!.Value, item.Quantity!.Value, item.UnitPrice!.Value)),
    ];

    private static Results<Ok<PurchaseOrderResponse>, ProblemHttpResult> ToResponse(
        Result<PurchaseOrderDetails> result) =>
        result.IsSuccess
            ? TypedResults.Ok(PurchaseOrderResponse.From(result.Value))
            : result.Error.ToProblem();
}
