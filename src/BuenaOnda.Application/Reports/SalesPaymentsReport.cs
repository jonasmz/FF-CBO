namespace BuenaOnda.Application.Reports;

/// <summary>Filtros combinables del informe de ventas y cobros (RN-11-15). Nulos o falsos no filtran.</summary>
public sealed record SalesPaymentsFilter(
    string? Status,
    bool WithDebt,
    long? PaymentMethodId,
    long? EmployeeId);

/// <summary>Una venta con el detalle de sus cobros; <c>Number</c> es el id de la venta.</summary>
public sealed record SalePaymentsEntry(
    long Id,
    long Number,
    DateTimeOffset Date,
    string SaleType,
    int? TableNumber,
    long? EmployeeId,
    string? EmployeeName,
    string Status,
    decimal TotalAmount,
    decimal AdjustedAmount,
    decimal PaidAmount,
    decimal RefundedAmount,
    decimal BalanceAmount,
    bool HasDebt,
    IReadOnlyList<SalePaymentLine> Payments);

public sealed record SalePaymentLine(
    long Id,
    DateTimeOffset PaidAt,
    long PaymentMethodId,
    string PaymentMethodName,
    decimal Amount,
    string? Reference,
    long UserId,
    string UserName,
    long CashRegisterSessionId);

/// <summary>Fila cruda de una venta: <c>Date</c> es la fecha en que se completó, o la de apertura si no se completó.</summary>
public sealed record SalePaymentsSaleRow(
    long Id,
    DateTimeOffset Date,
    string SaleType,
    int? TableNumber,
    long? EmployeeId,
    string? EmployeeName,
    string Status,
    decimal TotalAmount,
    decimal AdjustedAmount,
    decimal PaidAmount,
    decimal RefundedAmount);

/// <summary>Fila cruda de un cobro, con la venta a la que pertenece.</summary>
public sealed record SalePaymentRow(
    long SaleId,
    long Id,
    DateTimeOffset PaidAt,
    long PaymentMethodId,
    string PaymentMethodName,
    decimal Amount,
    string? Reference,
    long UserId,
    string UserName,
    long CashRegisterSessionId);

/// <summary>Línea de una venta, neta de anulaciones de producto confirmadas (cantidad e importe).</summary>
public sealed record SaleItemRow(long SaleId, long MenuItemId, string Name, decimal Quantity, decimal UnitPrice, decimal Amount);

/// <summary>Una venta completada con sus productos y sus cobros.</summary>
public sealed record SaleDetail(SalePaymentsEntry Sale, IReadOnlyList<SaleItemRow> Items);
