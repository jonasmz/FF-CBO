namespace BuenaOnda.Application.Reports;

/// <summary>Resumen de ventas completadas en el período, con los ajustes y reintegros confirmados en él.</summary>
public sealed record SalesReport(
    DateOnly From,
    DateOnly To,
    int Days,
    SalesReportTotals Totals,
    IReadOnlyList<TopProduct> TopProducts,
    IReadOnlyList<DailySales> DailySales);

public sealed record SalesReportTotals(
    long SalesCount,
    decimal SubtotalAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    long VoidCount,
    decimal VoidAmount,
    long CourtesyCount,
    decimal CourtesyAmount,
    long RefundCount,
    decimal RefundAmount,
    /// <summary>Total vendido menos anulaciones y cortesías confirmadas.</summary>
    decimal NetSalesAmount,
    /// <summary>Venta neta por venta completada.</summary>
    decimal AverageTicketAmount,
    /// <summary>Venta neta por día del período.</summary>
    decimal AverageDailyAmount);

/// <summary>Producto vendido: cantidad y monto netos de anulaciones de producto.</summary>
public sealed record TopProduct(long MenuItemId, string Name, decimal Quantity, decimal Amount);

public sealed record DailySales(DateOnly Date, long SalesCount, decimal TotalAmount);

/// <summary>Sumas crudas del período que entrega el puerto; el caso de uso calcula los promedios.</summary>
public sealed record SalesReportRaw(
    long SalesCount,
    decimal SubtotalAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    long VoidCount,
    decimal VoidAmount,
    long CourtesyCount,
    decimal CourtesyAmount,
    long RefundCount,
    decimal RefundAmount);
