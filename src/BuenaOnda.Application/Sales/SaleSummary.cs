using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Venta en un listado: sus datos y totales, sin el detalle.
/// </summary>
public sealed record SaleSummary(
    long Id,
    SaleType SaleType,
    SaleStatus Status,
    long? TableId,
    long? EmployeeId,
    long CreatedByUserId,
    decimal SubtotalAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal BalanceAmount,
    DateTimeOffset OpenedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CancelledAt)
{
    /// <param name="sale">Venta con sus cobros y ajustes confirmados.</param>
    public static SaleSummary From(Sale sale) => new(
        sale.Id,
        sale.SaleType,
        sale.Status,
        sale.TableId,
        sale.EmployeeId,
        sale.CreatedByUserId.Value,
        sale.SubtotalAmount.Amount,
        sale.DiscountAmount.Amount,
        sale.TotalAmount.Amount,
        sale.PaidAmount.Amount,
        sale.BalanceAmount.Amount,
        sale.OpenedAt,
        sale.CompletedAt,
        sale.CancelledAt);
}
