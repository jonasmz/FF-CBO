namespace BuenaOnda.Application.Reports;

/// <summary>
/// Cobros del período (por <c>paid_at</c>, menos devoluciones de dinero confirmadas en él) y deuda abierta de hoy.
/// </summary>
public sealed record CollectionsReport(
    DateOnly From,
    DateOnly To,
    int Days,
    CollectedTotals Collected,
    IReadOnlyList<CollectedByMethod> ByPaymentMethod,
    IReadOnlyList<CollectedByDay> ByDay,
    DebtSummary Debt,
    string? FromTime = null,
    string? ToTime = null);

public sealed record CollectedTotals(decimal PaidAmount, decimal RefundedAmount, decimal NetAmount);

public sealed record CollectedByMethod(
    long PaymentMethodId,
    string Name,
    decimal PaidAmount,
    decimal RefundedAmount,
    decimal NetAmount);

public sealed record CollectedByDay(DateOnly Date, decimal PaidAmount, decimal RefundedAmount, decimal NetAmount);

/// <summary>
/// Deuda abierta (foto de hoy, no depende del período), la generada y cobrada en el período y la tasa de cobro.
/// </summary>
public sealed record DebtSummary(
    DateOnly AsOf,
    long OpenCount,
    decimal OpenAmount,
    IReadOnlyList<DebtByAge> ByAge,
    IReadOnlyList<DebtByEmployee> ByEmployee,
    long GeneratedCount,
    decimal GeneratedAmount,
    decimal DebtCollectedAmount,
    decimal CollectedFromPeriodSales,
    decimal PeriodNetSales,
    /// <summary>Cobrado de las ventas completadas en el período entre su venta neta; null si la venta neta es 0.</summary>
    decimal? CollectionRate);

/// <summary>Tramo de antigüedad: <c>Key</c> es <c>0-7</c>, <c>8-30</c>, <c>31-60</c> o <c>60+</c>.</summary>
public sealed record DebtByAge(string Key, string Label, long Count, decimal Amount);

public sealed record DebtByEmployee(string Key, string Label, long Count, decimal Amount);

/// <summary>Fila cruda: cobros y devoluciones de un día y un medio.</summary>
public sealed record CollectionCell(DateOnly Date, long PaymentMethodId, string PaymentMethodName, decimal Paid, decimal Refunded);

/// <summary>Fila cruda: deuda abierta de un empleado con una antigüedad en días.</summary>
public sealed record DebtCell(int AgeDays, long? EmployeeId, string? EmployeeName, long DebtCount, decimal Amount);

/// <summary>Sumas crudas del período sobre las ventas completadas en él.</summary>
public sealed record PeriodDebtRaw(
    long GeneratedCount,
    decimal GeneratedAmount,
    decimal DebtCollectedAmount,
    decimal CollectedFromPeriodSales,
    decimal PeriodNetSales);
