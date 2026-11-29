using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Lo que genera confirmar un ajuste. Lo crea <see cref="Sale.ConfirmAdjustment"/>.
/// </summary>
/// <param name="Adjustment">Ajuste confirmado.</param>
/// <param name="CashEntry">
/// Asiento negativo, solo en una venta completada; en una abierta se crea al completarla.
/// </param>
/// <param name="StockMovements">Retornos de stock de una anulación con reposición en una venta completada.</param>
public sealed record AdjustmentConfirmation(
    SaleAdjustment Adjustment,
    CashEntry? CashEntry,
    IReadOnlyList<StockMovement> StockMovements);
