using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Cash;
using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Identity;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Application.Purchasing;
using BuenaOnda.Application.Reports;
using BuenaOnda.Application.Sales;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registra los casos de uso. Cada módulo agrega aquí los suyos.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<Login>();
        services.AddScoped<RefreshSession>();
        services.AddScoped<Logout>();
        services.AddScoped<ForgotPassword>();
        services.AddSingleton<PasswordResetThrottle>();
        services.AddScoped<ResetPassword>();
        services.AddScoped<ChangePassword>();
        services.AddScoped<UserQueries>();
        services.AddScoped<CreateUser>();
        services.AddScoped<UpdateUser>();
        services.AddScoped<UserActivation>();
        services.AddScoped<AuditQueries>();
        services.AddScoped<SettingsQueries>();
        services.AddScoped<UpdateSettings>();
        services.AddScoped<EmployeeQueries>();
        services.AddScoped<CreateEmployee>();
        services.AddScoped<UpdateEmployee>();
        services.AddScoped<EmployeeActivation>();
        services.AddScoped<LinkUserEmployee>();
        services.AddScoped<CategoryQueries>();
        services.AddScoped<PublicMenuQueries>();
        services.AddScoped<MenuItemImages>();
        services.AddScoped<ComboImages>();
        services.AddScoped<CreateCategory>();
        services.AddScoped<UpdateCategory>();
        services.AddScoped<MenuItemQueries>();
        services.AddScoped<CreateMenuItem>();
        services.AddScoped<UpdateMenuItem>();
        services.AddScoped<SetMenuItemAvailability>();
        services.AddScoped<ComboQueries>();
        services.AddScoped<CreateCombo>();
        services.AddScoped<UpdateCombo>();
        services.AddScoped<DiningTableQueries>();
        services.AddScoped<CreateDiningTable>();
        services.AddScoped<UpdateDiningTable>();
        services.AddScoped<IngredientQueries>();
        services.AddScoped<CreateIngredient>();
        services.AddScoped<UpdateIngredient>();
        services.AddScoped<StockMovementQueries>();
        services.AddScoped<ManualStockMovements>();
        services.AddScoped<RecipeQueries>();
        services.AddScoped<SetRecipe>();
        services.AddScoped<SupplierQueries>();
        services.AddScoped<CreateSupplier>();
        services.AddScoped<UpdateSupplier>();
        services.AddScoped<PurchaseOrderQueries>();
        services.AddScoped<CreatePurchaseOrder>();
        services.AddScoped<UpdatePurchaseOrder>();
        services.AddScoped<PurchaseOrderTransitions>();
        services.AddScoped<ReceivePurchaseOrder>();
        services.AddScoped<PaymentMethodQueries>();
        services.AddScoped<CreatePaymentMethod>();
        services.AddScoped<UpdatePaymentMethod>();
        services.AddScoped<CashSessionQueries>();
        services.AddScoped<OpenCashSession>();
        services.AddScoped<CloseCashSession>();
        services.AddScoped<GetCashSessionSummary>();
        services.AddScoped<GetSalesReport>();
        services.AddScoped<GetCollectionsReport>();
        services.AddScoped<GetSalesPaymentsReport>();
        services.AddScoped<GetCashReport>();
        services.AddScoped<GetPurchasesReport>();
        services.AddScoped<ExportReport>();
        services.AddScoped<CashEntryQueries>();
        services.AddScoped<RecordCashMovement>();
        services.AddScoped<SaleQueries>();
        services.AddScoped<OpenSale>();
        services.AddScoped<UpdateSale>();
        services.AddScoped<SaleItemOperations>();
        services.AddScoped<SaleDiscountOperations>();
        services.AddScoped<SaleComboOperations>();
        services.AddScoped<RecordPayment>();
        services.AddScoped<CompleteSale>();
        services.AddScoped<CancelSale>();
        services.AddScoped<AdjustmentQueries>();
        services.AddScoped<RequestAdjustment>();
        services.AddScoped<CancelAdjustment>();
        services.AddScoped<ConfirmAdjustment>();
        services.AddScoped<RefundQueries>();
        services.AddScoped<RequestRefund>();
        services.AddScoped<CancelRefund>();
        services.AddScoped<ConfirmRefund>();
        services.AddScoped<DiscountQueries>();
        services.AddScoped<CreateDiscount>();
        services.AddScoped<UpdateDiscount>();

        return services;
    }
}
