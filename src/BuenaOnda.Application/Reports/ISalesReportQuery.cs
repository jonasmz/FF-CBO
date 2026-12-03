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
}
