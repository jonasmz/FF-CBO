namespace BuenaOnda.Application.Reports;

/// <summary>Resumen de ventas completadas en el período, con los ajustes y reintegros confirmados en él.</summary>
public sealed record SalesReport(
    DateOnly From,
    DateOnly To,
    int Days,
    SalesReportTotals Totals,
    IReadOnlyList<TopProduct> TopProducts,
    IReadOnlyList<DailySales> DailySales,
    SalesBreakdowns Breakdowns,
    SalesComparison? Comparison,
    string? FromTime = null,
    string? ToTime = null);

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
    /// <summary>Venta neta por día del período; null si el rango lleva horas (RN-11-30).</summary>
    decimal? AverageDailyAmount,
    /// <summary>Días del período con al menos una venta completada.</summary>
    int ActiveDays,
    /// <summary>Venta neta por día con ventas; 0 si no hubo ninguno; null si el rango lleva horas (RN-11-30).</summary>
    decimal? AverageActiveDayAmount);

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

/// <summary>Indicador con su valor del período anterior; <c>DeltaPercent</c> es null si el previo es 0.</summary>
public sealed record SalesIndicator(
    string Key,
    bool HigherIsBetter,
    decimal Current,
    decimal Previous,
    decimal Delta,
    decimal? DeltaPercent);

/// <summary>Período anterior (igual longitud, inmediatamente previo) y la variación de cada indicador.</summary>
public sealed record SalesComparison(
    DateOnly PreviousFrom,
    DateOnly PreviousTo,
    IReadOnlyList<SalesIndicator> Indicators,
    string? PreviousFromTime = null,
    string? PreviousToTime = null);

/// <summary>Una línea de un desglose de venta neta (total vendido menos anulaciones y cortesías).</summary>
public sealed record BreakdownLine(string Key, string Label, long SalesCount, decimal NetAmount);

/// <summary>Categoría con la cantidad y el monto de sus líneas, netos de anulaciones de producto y antes de descuentos y cortesías.</summary>
public sealed record CategorySales(long CategoryId, string Name, decimal Quantity, decimal Amount);

/// <summary>Venta neta del período por tipo, empleado, medio de pago principal, hora y día de la semana (cada uno suma la venta neta) y por categoría.</summary>
public sealed record SalesBreakdowns(
    IReadOnlyList<BreakdownLine> BySaleType,
    IReadOnlyList<BreakdownLine> ByEmployee,
    IReadOnlyList<BreakdownLine> ByPaymentMethod,
    IReadOnlyList<BreakdownLine> ByHour,
    IReadOnlyList<BreakdownLine> ByWeekday,
    IReadOnlyList<CategorySales> ByCategory);

/// <summary>Venta neta de un grupo de ventas con las mismas dimensiones; el caso de uso lo agrupa por cada desglose.</summary>
public sealed record NetSalesCell(
    string SaleType,
    long? EmployeeId,
    string? EmployeeName,
    long? PaymentMethodId,
    string? PaymentMethodName,
    int Hour,
    int IsoWeekday,
    long SalesCount,
    decimal NetAmount);
