using BuenaOnda.Api.Administration;
using BuenaOnda.Api.Audit;
using BuenaOnda.Api.Cash;
using BuenaOnda.Api.Catalog;
using BuenaOnda.Api.Health;
using BuenaOnda.Api.Identity;
using BuenaOnda.Api.Inventory;
using BuenaOnda.Api.PrintAgent;
using BuenaOnda.Api.Public;
using BuenaOnda.Api.Purchasing;
using BuenaOnda.Api.Reports;
using BuenaOnda.Api.Sales;

namespace BuenaOnda.Api;

internal static class Endpoints
{
    /// <summary>
    /// Publica los endpoints de todos los módulos.
    /// </summary>
    public static void MapEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapHealthEndpoints();

        // Cada módulo de negocio agrega su grupo bajo este prefijo: api.MapSalesEndpoints().
        var api = routes.MapGroup("/api/v1")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        api.MapAuthEndpoints();
        api.MapPublicMenuEndpoints();
        api.MapUserEndpoints();
        api.MapAuditEndpoints();
        api.MapSettingsEndpoints();
        api.MapEmployeeEndpoints();
        api.MapCategoryEndpoints();
        api.MapMenuItemEndpoints();
        api.MapComboEndpoints();
        api.MapDiningTableEndpoints();
        api.MapIngredientEndpoints();
        api.MapStockMovementEndpoints();
        api.MapRecipeEndpoints();
        api.MapSupplierEndpoints();
        api.MapPurchaseOrderEndpoints();
        api.MapPaymentMethodEndpoints();
        api.MapCashSessionEndpoints();
        api.MapDiscountEndpoints();
        api.MapSaleEndpoints();
        api.MapAdjustmentEndpoints();
        api.MapRefundEndpoints();
        api.MapReportEndpoints();
        api.MapPrintAgentEndpoints();
    }
}
