using BuenaOnda.Api.Common;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Sales;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;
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

        sales.MapGet("/", ListAsync)
            .WithName("ListSales")
            .WithSummary("Lista las ventas")
            .WithDescription(
                "ADMIN o CASHIER. De la abierta más recientemente a la más antigua, con sus totales, lo cobrado "
                + "y el saldo. Filtros opcionales y combinables: status (OPEN, COMPLETED o CANCELLED), tableId, "
                + "employeeId, withDebt (true: solo completadas con saldo pendiente), withCourtesy (true: solo con alguna cortesía confirmada), y from (incluido) y to "
                + "(excluido) sobre la apertura, en ISO 8601; sin zona se toman como UTC. Paginado: page desde 1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        sales.MapGet("/{id:long}", GetAsync)
            .WithName(GetSaleRoute)
            .WithSummary("Consulta una venta")
            .WithDescription(
                "ADMIN o CASHIER. Incluye las líneas, los descuentos, los cobros, el total, lo cobrado y el "
                + "saldo.")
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
                + "decimales y el total de línea, a dos. Repetir un producto crea otra línea. Los descuentos y "
                + "ajustes se recalculan; si los descuentos dejaran de admitirse, o el total no cubriera los "
                + "ajustes confirmados y lo cobrado, responde 422. Devuelve la venta.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapPut("/{id:long}/items/{itemId:long}", ChangeItemAsync)
            .WithName("UpdateSaleItem")
            .WithSummary("Cambia una línea de una venta")
            .WithDescription(
                "ADMIN o CASHIER y solo en OPEN (409). Reemplaza la cantidad y las observaciones; el precio no "
                + "cambia. Requiere la versión leída de la venta: si cambió desde entonces responde 409. Los "
                + "descuentos y ajustes se recalculan; si los descuentos sumaran el subtotal o más, la cantidad "
                + "quedara por debajo de la ya ajustada o el total no cubriera los ajustes confirmados y lo "
                + "cobrado, responde 422. Una línea de un combo no se cambia sola (409). Devuelve la venta.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapDelete("/{id:long}/items/{itemId:long}", RemoveItemAsync)
            .WithName("RemoveSaleItem")
            .WithSummary("Quita una línea de una venta")
            .WithDescription(
                "ADMIN o CASHIER y solo en OPEN (409). Los descuentos se recalculan; si sumaran el subtotal o "
                + "más responde 422 y hay que quitar antes el descuento. Tampoco puede quedar el total por "
                + "debajo de los ajustes confirmados y lo cobrado, ni se puede quitar una línea con ajustes, en "
                + "cualquier estado (422), ni una línea de un combo, que se quita con él (409). Al quitar la "
                + "última línea se quitan también los descuentos. Devuelve la venta.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapPost("/{id:long}/combos", AddComboAsync)
            .WithName("AddSaleCombo")
            .WithSummary("Agrega un combo a una venta")
            .WithDescription(
                "ADMIN o CASHIER y solo en OPEN (409). El combo debe ofrecerse: activo y con todos sus "
                + "productos disponibles (422). Crea un combo en la venta y una línea por producto, de cantidad "
                + "= la del producto en el combo × la cantidad de combos, con su nombre y precio actuales. El "
                + "descuento del combo es un porcentaje del total de sus líneas, redondeado, o el importe fijo "
                + "por la cantidad, y debe ser menor que ese total (422). No se admite con descuentos de la "
                + "venta aplicados (422). Devuelve la venta.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapPut("/{id:long}/combos/{saleComboId:long}", ChangeComboAsync)
            .WithName("UpdateSaleCombo")
            .WithSummary("Cambia la cantidad de un combo de una venta")
            .WithDescription(
                "ADMIN o CASHIER y solo en OPEN (409). Recalcula sus líneas, que conservan su precio, y su "
                + "descuento. No se admite si alguna de sus líneas tiene ajustes, o si el total no cubriera los "
                + "ajustes confirmados y lo cobrado (422). Devuelve la venta.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapDelete("/{id:long}/combos/{saleComboId:long}", RemoveComboAsync)
            .WithName("RemoveSaleCombo")
            .WithSummary("Quita un combo de una venta")
            .WithDescription(
                "ADMIN o CASHIER y solo en OPEN (409). Quita el combo con sus líneas. No se admite si alguna "
                + "de sus líneas tiene ajustes, o si el total no cubriera los ajustes confirmados y lo cobrado "
                + "(422). Devuelve la venta.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapPost("/{id:long}/discounts", ApplyDiscountAsync)
            .WithName("ApplySaleDiscount")
            .WithSummary("Aplica un descuento a una venta")
            .WithDescription(
                "ADMIN o CASHIER y solo en OPEN (409). El descuento debe estar activo y vigente hoy (422) y no "
                + "estar ya en la venta (409). Cada descuento se calcula sobre el subtotal; la suma debe ser "
                + "menor que este, ninguno puede quedar en 0 y el total no puede quedar por debajo de los "
                + "ajustes confirmados y lo cobrado (422). No se admite en una venta con combos (422). Los "
                + "ajustes se recalculan. Devuelve la venta.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapDelete("/{id:long}/discounts/{discountId:long}", RemoveDiscountAsync)
            .WithName("RemoveSaleDiscount")
            .WithSummary("Quita un descuento de una venta")
            .WithDescription(
                "ADMIN o CASHIER y solo en OPEN (409). Si la venta no tiene el descuento responde 404. "
                + "Devuelve la venta.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        sales.MapPost("/{id:long}/payments", RecordPaymentAsync)
            .WithName("RecordSalePayment")
            .WithSummary("Registra un cobro de una venta")
            .WithDescription(
                "ADMIN o CASHIER, en una venta OPEN o COMPLETED (409 si está cancelada). Exige una caja abierta "
                + "(409) y un medio de pago activo (422). amount, mayor que 0 y redondeado a dos decimales, es "
                + "lo aplicado a la venta, sin el vuelto, y no puede superar el saldo (422). Los cobros no se "
                + "editan ni eliminan. Devuelve la venta.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapPost("/{id:long}/complete", CompleteAsync)
            .WithName("CompleteSale")
            .WithSummary("Completa una venta")
            .WithDescription(
                "ADMIN o CASHIER, sin cuerpo. Exige una venta OPEN (409; sales.already_completed si ya se "
                + "completó), una caja abierta (409), al menos una línea y total mayor que 0 (422). No exige "
                + "cobros. En una sola transacción la marca COMPLETED, crea el asiento SALE por el total y uno "
                + "negativo por cada ajuste confirmado, y descuenta el stock según las recetas vigentes, sin lo "
                + "anulado con restock; puede quedar negativo. Devuelve la venta.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        sales.MapPost("/{id:long}/cancel", CancelAsync)
            .WithName("CancelSale")
            .WithSummary("Cancela una venta")
            .WithDescription(
                "ADMIN o CASHIER. Exige una venta OPEN (409; sales.already_completed si está completada), sin "
                + "cobros (422) y un motivo. No genera asientos ni consume stock, cancela los ajustes "
                + "pendientes y libera la mesa. Devuelve la venta.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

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

    private static async Task<Results<Ok<Page<SaleSummaryResponse>>, ProblemHttpResult>> ListAsync(
        string? status,
        long? tableId,
        long? employeeId,
        bool? withDebt,
        bool? withCourtesy,
        DateTimeOffset? from,
        DateTimeOffset? to,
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

        if (!TryParseStatus(status, out var requestedStatus))
        {
            return SalesErrors.InvalidStatus.ToProblem();
        }

        var filter = new SaleFilter
        {
            Status = requestedStatus,
            TableId = tableId,
            EmployeeId = employeeId,
            WithDebt = withDebt == true,
            WithCourtesy = withCourtesy == true,
            From = from,
            To = to,
        };
        var result = await queries.ListAsync(filter, request.Value, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        return TypedResults.Ok(new Page<SaleSummaryResponse>(
            [.. result.Value.Items.Select(SaleSummaryResponse.From)], result.Value.Total));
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

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> AddComboAsync(
        long id,
        AddSaleComboRequest request,
        SaleComboOperations operations,
        CancellationToken cancellationToken) =>
        ToResponse(await operations.AddAsync(
            id, request.ComboId!.Value, request.Quantity!.Value, cancellationToken));

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> ChangeComboAsync(
        long id,
        long saleComboId,
        UpdateSaleComboRequest request,
        SaleComboOperations operations,
        CancellationToken cancellationToken) =>
        ToResponse(await operations.ChangeAsync(id, saleComboId, request.Quantity!.Value, cancellationToken));

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> RemoveComboAsync(
        long id,
        long saleComboId,
        SaleComboOperations operations,
        CancellationToken cancellationToken) =>
        ToResponse(await operations.RemoveAsync(id, saleComboId, cancellationToken));

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> ApplyDiscountAsync(
        long id,
        ApplyDiscountRequest request,
        SaleDiscountOperations operations,
        CancellationToken cancellationToken) =>
        ToResponse(await operations.ApplyAsync(id, request.DiscountId!.Value, cancellationToken));

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> RemoveDiscountAsync(
        long id,
        long discountId,
        SaleDiscountOperations operations,
        CancellationToken cancellationToken) =>
        ToResponse(await operations.RemoveAsync(id, discountId, cancellationToken));

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> RecordPaymentAsync(
        long id,
        RecordPaymentRequest request,
        RecordPayment recordPayment,
        CancellationToken cancellationToken) =>
        ToResponse(await recordPayment.ExecuteAsync(
            id, request.PaymentMethodId!.Value, request.Amount!.Value, request.Reference, cancellationToken));

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> CompleteAsync(
        long id,
        CompleteSale completeSale,
        CancellationToken cancellationToken) =>
        ToResponse(await completeSale.ExecuteAsync(id, cancellationToken));

    private static async Task<Results<Ok<SaleResponse>, ProblemHttpResult>> CancelAsync(
        long id,
        CancelSaleRequest request,
        CancelSale cancelSale,
        CancellationToken cancellationToken) =>
        ToResponse(await cancelSale.ExecuteAsync(id, request.Reason, cancellationToken));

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

    // La consulta no pasa por el conversor JSON: aquí se leen los mismos códigos. Vacío no filtra.
    private static bool TryParseStatus(string? code, out SaleStatus? status)
    {
        status = code?.ToUpperInvariant() switch
        {
            "OPEN" => SaleStatus.Open,
            "COMPLETED" => SaleStatus.Completed,
            "CANCELLED" => SaleStatus.Cancelled,
            _ => null,
        };

        return status is not null || string.IsNullOrEmpty(code);
    }

    private static Results<Ok<SaleResponse>, ProblemHttpResult> ToResponse(Result<SaleDetails> result) =>
        result.IsSuccess
            ? TypedResults.Ok(SaleResponse.From(result.Value))
            : result.Error.ToProblem();
}
