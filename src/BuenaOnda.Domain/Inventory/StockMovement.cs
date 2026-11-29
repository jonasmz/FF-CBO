using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Purchasing;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Domain.Inventory;

/// <summary>
/// Cambio de stock de un ingrediente. No se edita ni elimina: se corrige con otro (RN-05-08).
/// </summary>
public sealed class StockMovement : Entity<long>
{
    public const int ReasonMaxLength = 500;

    /// <summary>Mayor cantidad, en valor absoluto, que admite la persistencia.</summary>
    public const decimal MaxQuantity = 9_999_999_999.9999m;

    // Para reconstruirlo desde la persistencia.
    private StockMovement()
    {
    }

    public long IngredientId { get; private set; }

    public StockMovementType MovementType { get; private set; }

    /// <summary>Cantidad con signo: positiva suma stock. Nunca 0 (RN-05-05).</summary>
    public Quantity QuantityDelta { get; private set; }

    /// <summary>Costo por unidad base al registrarlo.</summary>
    public decimal? UnitCost { get; private set; }

    /// <summary>Empleado vinculado con el usuario que lo registró, si tiene.</summary>
    public long? EmployeeId { get; private set; }

    public UserId? UserId { get; private set; }

    public string? Reason { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>Línea de compra que originó el movimiento; solo la tiene uno de compra.</summary>
    public long? PurchaseOrderItemId { get; private set; }

    /// <summary>Línea de venta que originó el movimiento; solo la tiene uno de venta.</summary>
    public long? SaleItemId { get; private set; }

    /// <summary>Anulación que repuso stock; la tiene el retorno que originó una.</summary>
    public long? SaleAdjustmentId { get; private set; }

    /// <summary>Línea de reintegro que repuso stock; la tiene el retorno que originó una.</summary>
    public long? SaleRefundItemId { get; private set; }

    /// <summary>Merma: resta la cantidad perdida (RN-05-06).</summary>
    /// <param name="quantity">Cantidad perdida, mayor que 0.</param>
    public static Result<StockMovement> Waste(
        Ingredient ingredient,
        decimal quantity,
        string reason,
        UserId userId,
        long? employeeId,
        DateTimeOffset now)
    {
        if (quantity is <= 0 or > MaxQuantity || Quantity.From(quantity) == Quantity.Zero)
        {
            return InventoryErrors.InvalidWasteQuantity;
        }

        return Manual(
            StockMovementType.Waste, ingredient, Quantity.From(-quantity), reason, userId, employeeId, now);
    }

    /// <summary>Ajuste en cualquier sentido (RN-05-06).</summary>
    /// <param name="quantityDelta">Cantidad que suma, o resta si es negativa.</param>
    public static Result<StockMovement> Adjustment(
        Ingredient ingredient,
        decimal quantityDelta,
        string reason,
        UserId userId,
        long? employeeId,
        DateTimeOffset now)
    {
        if (quantityDelta is < -MaxQuantity or > MaxQuantity || Quantity.From(quantityDelta) == Quantity.Zero)
        {
            return InventoryErrors.InvalidAdjustmentQuantity;
        }

        return Manual(
            StockMovementType.Adjustment,
            ingredient,
            Quantity.From(quantityDelta),
            reason,
            userId,
            employeeId,
            now);
    }

    // Entrada por una línea recibida, con su costo (RN-06-08). Admite ingredientes inactivos (RN-06-12).
    internal static StockMovement Purchase(
        PurchaseOrderItem item,
        UserId userId,
        long? employeeId,
        DateTimeOffset now) => new()
    {
        IngredientId = item.IngredientId,
        MovementType = StockMovementType.Purchase,
        QuantityDelta = item.Quantity,
        UnitCost = item.UnitPrice,
        PurchaseOrderItemId = item.Id,
        EmployeeId = employeeId,
        UserId = userId,
        OccurredAt = now,
    };

    // Salida por una línea vendida, con el costo vigente. Admite ingredientes inactivos: RN-05-12 solo
    // impide recetas, compras y movimientos manuales.
    internal static StockMovement Consumption(
        SaleItem item,
        Ingredient ingredient,
        Quantity quantity,
        UserId userId,
        long? employeeId,
        DateTimeOffset now) => new()
    {
        IngredientId = ingredient.Id,
        MovementType = StockMovementType.Sale,
        QuantityDelta = Quantity.From(-quantity.Value),
        UnitCost = ingredient.UnitPrice,
        SaleItemId = item.Id,
        EmployeeId = employeeId,
        UserId = userId,
        OccurredAt = now,
    };

    // Reposición por una anulación, con el costo al que se consumió.
    internal static StockMovement AdjustmentReturn(
        SaleAdjustment adjustment,
        IngredientReturn returned,
        UserId userId,
        long? employeeId,
        DateTimeOffset now) => new()
    {
        IngredientId = returned.Consumption.IngredientId,
        MovementType = StockMovementType.Return,
        QuantityDelta = returned.Quantity,
        UnitCost = returned.Consumption.UnitCost,
        SaleAdjustmentId = adjustment.Id,
        EmployeeId = employeeId,
        UserId = userId,
        OccurredAt = now,
    };

    // Reposición por un reintegro, con el costo al que se consumió.
    internal static StockMovement RefundReturn(
        RefundItem item,
        IngredientReturn returned,
        UserId userId,
        long? employeeId,
        DateTimeOffset now) => new()
    {
        IngredientId = returned.Consumption.IngredientId,
        MovementType = StockMovementType.Return,
        QuantityDelta = returned.Quantity,
        UnitCost = returned.Consumption.UnitCost,
        SaleRefundItemId = item.Id,
        EmployeeId = employeeId,
        UserId = userId,
        OccurredAt = now,
    };

    // Mermas y ajustes: exigen motivo y usuario (RN-05-07) y un ingrediente activo (RN-05-12).
    private static Result<StockMovement> Manual(
        StockMovementType type,
        Ingredient ingredient,
        Quantity quantityDelta,
        string reason,
        UserId userId,
        long? employeeId,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(ingredient);

        var newReason = reason?.Trim() ?? string.Empty;

        if (newReason.Length is 0 or > ReasonMaxLength)
        {
            return InventoryErrors.InvalidReason;
        }

        if (!ingredient.IsActive)
        {
            return InventoryErrors.IngredientInactive;
        }

        return new StockMovement
        {
            IngredientId = ingredient.Id,
            MovementType = type,
            QuantityDelta = quantityDelta,
            UnitCost = ingredient.UnitPrice,
            EmployeeId = employeeId,
            UserId = userId,
            Reason = newReason,
            OccurredAt = now,
        };
    }
}
