using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Reports;

public interface ISalesPaymentsQuery
{
    /// <summary>
    /// Ventas completadas en [from, to) y las que recibieron un cobro en él, filtradas, de la más reciente a la más antigua.
    /// </summary>
    Task<Page<SalePaymentsSaleRow>> ListSalesAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        SalesPaymentsFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default);

    /// <summary>Todos los cobros de las ventas indicadas.</summary>
    Task<IReadOnlyList<SalePaymentRow>> GetPaymentsAsync(
        IReadOnlyCollection<long> saleIds,
        CancellationToken cancellationToken = default);

    /// <summary>Líneas de las ventas indicadas, netas de anulaciones de producto; se omiten las anuladas por completo.</summary>
    Task<IReadOnlyList<SaleItemRow>> GetItemsAsync(
        IReadOnlyCollection<long> saleIds,
        CancellationToken cancellationToken = default);
}
