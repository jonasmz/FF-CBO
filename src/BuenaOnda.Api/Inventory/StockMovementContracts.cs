using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Api.Inventory;

/// <summary>Merma: <c>quantity</c> es la cantidad perdida, en la unidad base.</summary>
public sealed record RecordWasteRequest(
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(typeof(decimal), "0.0001", "9999999999.9999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "La cantidad debe estar entre 0,0001 y 9999999999,9999.")]
    decimal? Quantity,
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [MaxLength(500, ErrorMessage = "El motivo no puede superar los 500 caracteres.")]
    string Reason);

/// <summary>
/// Ajuste: <c>quantityDelta</c> suma al stock, o resta si es negativa; no puede ser 0.
/// </summary>
public sealed record RecordAdjustmentRequest(
    [Required(ErrorMessage = "La cantidad es obligatoria.")]
    [Range(typeof(decimal), "-9999999999.9999", "9999999999.9999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "La cantidad no puede superar 9999999999,9999 en ningún sentido.")]
    decimal? QuantityDelta,
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [MaxLength(500, ErrorMessage = "El motivo no puede superar los 500 caracteres.")]
    string Reason);

/// <summary>Movimiento de stock; <c>quantityDelta</c> es negativa cuando resta.</summary>
public sealed record StockMovementResponse(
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
    internal static StockMovementResponse From(StockMovementDetails movement) => new(
        movement.Id,
        movement.IngredientId,
        movement.MovementType,
        movement.QuantityDelta,
        movement.UnitCost,
        movement.Reason,
        movement.UserId,
        movement.EmployeeId,
        movement.OccurredAt);
}
