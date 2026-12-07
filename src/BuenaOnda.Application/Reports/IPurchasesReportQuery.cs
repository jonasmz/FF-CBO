namespace BuenaOnda.Application.Reports;

public interface IPurchasesReportQuery
{
    /// <summary>Órdenes recibidas (<c>received_at</c>) en [from, to), por proveedor.</summary>
    Task<IReadOnlyList<PurchasesBySupplier>> GetBySupplierAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default);

    /// <summary>Ingredientes de las órdenes recibidas en [from, to), de mayor a menor gasto.</summary>
    Task<IReadOnlyList<PurchasesByIngredient>> GetByIngredientAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default);

    /// <summary>Costo actual de la receta de cada producto; null si no tiene receta o un ingrediente no tiene costo.</summary>
    Task<IReadOnlyList<ProductCostRow>> GetProductCostsAsync(CancellationToken cancellationToken = default);
}

public sealed record ProductCostRow(long MenuItemId, string Name, decimal Price, decimal? CostAmount);
