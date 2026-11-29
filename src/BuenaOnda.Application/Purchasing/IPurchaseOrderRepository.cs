using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

public interface IPurchaseOrderRepository
{
    /// <summary>Órdenes sin sus líneas, de la fecha más reciente a la más antigua.</summary>
    Task<Page<PurchaseOrder>> ListAsync(PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>Orden con sus líneas.</summary>
    Task<PurchaseOrder?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Si otra orden, distinta de <paramref name="exceptId"/>, ya usa el número.</summary>
    Task<bool> IsOrderNumberTakenAsync(
        string orderNumber,
        long? exceptId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Si el ingrediente figura en una orden en borrador o pedida (RN-06-11).</summary>
    Task<bool> IsIngredientPendingAsync(long ingredientId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda la orden de inmediato, dentro de la transacción en curso, para asignarle los identificadores.
    /// </summary>
    Task AddAsync(PurchaseOrder order, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda de inmediato los cambios de la orden, dentro de la transacción en curso, para asignar los
    /// identificadores de sus líneas nuevas.
    /// </summary>
    Task SaveAsync(PurchaseOrder order, CancellationToken cancellationToken = default);
}
