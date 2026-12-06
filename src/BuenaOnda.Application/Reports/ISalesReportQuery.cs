namespace BuenaOnda.Application.Reports;

public interface ISalesReportQuery
{
    /// <summary>Sumas del período: ventas completadas en [from, to) y ajustes y reintegros confirmados en él.</summary>
    Task<SalesReportRaw> GetTotalsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default);

    /// <summary>Productos más vendidos del período, por cantidad.</summary>
    Task<IReadOnlyList<TopProduct>> GetTopProductsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        int limit,
        CancellationToken cancellationToken = default);

    /// <summary>Ventas completadas por día, en la zona del restaurante.</summary>
    Task<IReadOnlyList<DailySales>> GetDailySalesAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        string timeZone,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Venta neta del período agrupada por dimensiones: total de las ventas completadas en [from, to) menos las
    /// anulaciones de producto y cortesías confirmadas en él, atribuidas a la venta de origen.
    /// </summary>
    Task<IReadOnlyList<NetSalesCell>> GetNetSalesCellsAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        string timeZone,
        CancellationToken cancellationToken = default);

    /// <summary>Ventas por categoría del período, netas de anulaciones de producto.</summary>
    Task<IReadOnlyList<CategorySales>> GetCategorySalesAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken cancellationToken = default);
}
