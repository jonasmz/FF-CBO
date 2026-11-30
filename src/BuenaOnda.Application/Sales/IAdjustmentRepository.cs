using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Consulta de ajustes. Se crean y se modifican a través de su venta.
/// </summary>
public interface IAdjustmentRepository
{
    /// <summary>Ajustes, del más reciente al más antiguo; sin estado o sin venta, los de cualquiera.</summary>
    Task<Page<SaleAdjustment>> ListAsync(
        AdjustmentStatus? status,
        long? saleId,
        PageRequest page,
        CancellationToken cancellationToken = default);

    /// <summary>Venta de un ajuste, o <c>null</c> si no existe.</summary>
    Task<long?> FindSaleIdAsync(long id, CancellationToken cancellationToken = default);
}
