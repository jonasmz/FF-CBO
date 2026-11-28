using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>
/// Datos de un movimiento de stock.
/// </summary>
public sealed record StockMovementDetails(
    long Id,
    long IngredientId,
    StockMovementType MovementType,
    decimal QuantityDelta,
    decimal? UnitCost,
    string? Reason,
    long? UserId,
    long? EmployeeId,
    DateTimeOffset OccurredAt)
{
    /// <param name="movement">Movimiento ya guardado.</param>
    public static StockMovementDetails From(StockMovement movement) => new(
        movement.Id,
        movement.IngredientId,
        movement.MovementType,
        movement.QuantityDelta.Value,
        movement.UnitCost,
        movement.Reason,
        movement.UserId?.Value,
        movement.EmployeeId,
        movement.OccurredAt);
}
