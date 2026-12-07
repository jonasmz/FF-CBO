namespace BuenaOnda.Application.Reports;

/// <summary>Compras recibidas en el período y margen teórico actual (RN-11-17 y RN-11-18).</summary>
public sealed record PurchasesReport(
    DateOnly From,
    DateOnly To,
    int OrderCount,
    decimal TotalAmount,
    IReadOnlyList<PurchasesBySupplier> Suppliers,
    IReadOnlyList<PurchasesByIngredient> Ingredients,
    IReadOnlyList<ProductMargin> Margins,
    string? FromTime = null,
    string? ToTime = null);

public sealed record PurchasesBySupplier(long SupplierId, string Name, int OrderCount, decimal Amount);

public sealed record PurchasesByIngredient(
    long IngredientId,
    string Name,
    string BaseUnit,
    decimal Quantity,
    decimal Amount);

/// <summary>
/// Margen teórico con el costo actual de los ingredientes. Sin receta o con un ingrediente sin costo,
/// <c>CostAmount</c>, <c>MarginAmount</c> y <c>MarginPercent</c> son null.
/// </summary>
public sealed record ProductMargin(
    long MenuItemId,
    string Name,
    decimal Price,
    decimal? CostAmount,
    decimal? MarginAmount,
    decimal? MarginPercent);
