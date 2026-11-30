using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Consulta de reintegros. Se crean y se modifican a través de su venta.
/// </summary>
public interface IRefundRepository
{
    /// <summary>
    /// Reintegros con sus líneas y devoluciones, del más reciente al más antiguo; sin estado o sin venta, los de
    /// cualquiera.
    /// </summary>
    Task<Page<Refund>> ListAsync(
        RefundStatus? status,
        long? saleId,
        PageRequest page,
        CancellationToken cancellationToken = default);

    /// <summary>Reintegro con sus líneas y devoluciones.</summary>
    Task<Refund?> FindAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Venta de un reintegro, o <c>null</c> si no existe.</summary>
    Task<long?> FindSaleIdAsync(long id, CancellationToken cancellationToken = default);
}
