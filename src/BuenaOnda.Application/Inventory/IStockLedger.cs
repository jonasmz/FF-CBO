using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;

namespace BuenaOnda.Application.Inventory;

/// <summary>
/// Libro de stock: el único camino para mover stock.
/// </summary>
/// <remarks>
/// Los bloqueos y <see cref="RecordAsync"/> se llaman dentro de una transacción.
/// </remarks>
public interface IStockLedger
{
    /// <summary>
    /// Ingrediente con sus datos vigentes; hasta que termine la transacción ninguna otra puede cambiarlo.
    /// </summary>
    Task<Ingredient?> LockAsync(long ingredientId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Como <see cref="LockAsync"/> para varios ingredientes, bloqueados en orden de identificador. Omite los
    /// que no existen.
    /// </summary>
    Task<IReadOnlyList<Ingredient>> LockManyAsync(
        IReadOnlyCollection<long> ingredientIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los movimientos y actualiza los saldos, bloqueando los ingredientes en orden de identificador.
    /// Los movimientos quedan con identificador asignado. Si falla, la transacción debe revertirse.
    /// </summary>
    Task<Result> RecordAsync(
        IReadOnlyCollection<StockMovement> movements,
        CancellationToken cancellationToken = default);

    /// <summary>Consumos de una línea de venta y los retornos que ya generaron anulaciones y reintegros.</summary>
    Task<IReadOnlyList<StockMovement>> ListForSaleItemAsync(
        long saleItemId,
        CancellationToken cancellationToken = default);

    /// <summary>Movimientos de un ingrediente, del más reciente al más antiguo.</summary>
    Task<Page<StockMovement>> ListAsync(
        long ingredientId,
        PageRequest page,
        CancellationToken cancellationToken = default);

    Task<bool> HasMovementsAsync(long ingredientId, CancellationToken cancellationToken = default);
}
