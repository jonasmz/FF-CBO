using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Domain.Sales;

/// <summary>
/// Lo que genera confirmar un reintegro. Lo crea <see cref="Sale.ConfirmRefund"/>.
/// </summary>
/// <param name="Refund">Reintegro confirmado, con sus devoluciones.</param>
/// <param name="CashEntry">Asiento negativo por el total (RN-09-22).</param>
/// <param name="StockMovements">Retornos de stock de las líneas con reposición (RN-09-23).</param>
public sealed record RefundConfirmation(
    Refund Refund,
    CashEntry CashEntry,
    IReadOnlyList<StockMovement> StockMovements);
