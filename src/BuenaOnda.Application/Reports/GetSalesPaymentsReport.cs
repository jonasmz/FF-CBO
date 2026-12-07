using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Reports;

/// <summary>
/// Ventas con el detalle de sus cobros (RN-11-13 a RN-11-15). Entran las completadas en el período y las que
/// recibieron un cobro en él. Solo ADMIN.
/// </summary>
public sealed class GetSalesPaymentsReport(
    ISalesPaymentsQuery query,
    IRestaurantCalendar calendar,
    ICurrentUser currentUser)
{
    /// <summary>Tope de ventas de una exportación (RN-11-20).</summary>
    public const int MaxExportSales = 20_000;

    private static readonly string[] Statuses = ["OPEN", "COMPLETED", "CANCELLED"];

    public async Task<Result<Page<SalePaymentsEntry>>> ExecuteAsync(
        ReportRangeInput input,
        SalesPaymentsFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var range = Validate(input, ref filter);

        if (range.IsFailure)
        {
            return range.Error;
        }

        var sales = await query.ListSalesAsync(range.Value.Start, range.Value.End, filter, page, cancellationToken);

        return new Page<SalePaymentsEntry>(await AssembleAsync(sales.Items, cancellationToken), sales.Total);
    }

    /// <summary>Todas las ventas del informe para exportar, con tope de <see cref="MaxExportSales"/>.</summary>
    public async Task<Result<IReadOnlyList<SalePaymentsEntry>>> ExportAsync(
        ReportRangeInput input,
        SalesPaymentsFilter filter,
        CancellationToken cancellationToken = default)
    {
        var range = Validate(input, ref filter);

        if (range.IsFailure)
        {
            return range.Error;
        }

        return await ListAllAsync(range.Value.Start, range.Value.End, filter, cancellationToken);
    }

    /// <summary>Ventas completadas con saldo hoy, de cualquier fecha (foto de hoy), con tope de exportación.</summary>
    public async Task<Result<IReadOnlyList<SalePaymentsEntry>>> ListOpenDebtsAsync(CancellationToken cancellationToken = default)
    {
        var tomorrow = ReportRange.Create(
            new ReportRangeInput(calendar.Today.AddDays(1), calendar.Today.AddDays(1)),
            TimeZoneInfo.FindSystemTimeZoneById(calendar.TimeZone));

        return await ListAllAsync(
            DateTimeOffset.UnixEpoch,
            tomorrow.Value.Start,
            new SalesPaymentsFilter("COMPLETED", true, null, null),
            cancellationToken);
    }

    /// <summary>Líneas de las ventas indicadas; solo para exportaciones, que ya validaron el rol.</summary>
    public Task<IReadOnlyList<SaleItemRow>> GetItemsAsync(
        IReadOnlyCollection<long> saleIds, CancellationToken cancellationToken = default) =>
        query.GetItemsAsync(saleIds, cancellationToken);

    private Result<ReportRange> Validate(ReportRangeInput input, ref SalesPaymentsFilter filter)
    {
        if (currentUser.Role != Role.Admin)
        {
            return ReportErrors.AdminOnly;
        }

        var range = ReportRange.Create(input, TimeZoneInfo.FindSystemTimeZoneById(calendar.TimeZone));

        if (range.IsFailure)
        {
            return range.Error;
        }

        if (filter.Status is not null)
        {
            filter = filter with { Status = filter.Status.ToUpperInvariant() };

            if (!Statuses.Contains(filter.Status))
            {
                return ReportErrors.InvalidStatus;
            }
        }

        return range;
    }

    private async Task<Result<IReadOnlyList<SalePaymentsEntry>>> ListAllAsync(
        DateTimeOffset start,
        DateTimeOffset end,
        SalesPaymentsFilter filter,
        CancellationToken cancellationToken)
    {
        var sales = await query.ListSalesAsync(start, end, filter, PageRequest.ForExport(MaxExportSales), cancellationToken);

        if (sales.Total > MaxExportSales)
        {
            return ReportErrors.TooLarge;
        }

        return Result<IReadOnlyList<SalePaymentsEntry>>.Success(await AssembleAsync(sales.Items, cancellationToken));
    }

    private async Task<IReadOnlyList<SalePaymentsEntry>> AssembleAsync(
        IReadOnlyList<SalePaymentsSaleRow> sales,
        CancellationToken cancellationToken)
    {
        var payments = (await query.GetPaymentsAsync([.. sales.Select(s => s.Id)], cancellationToken))
            .ToLookup(p => p.SaleId);

        return [.. sales.Select(s =>
        {
            var balance = s.TotalAmount - s.AdjustedAmount - s.PaidAmount;

            return new SalePaymentsEntry(
                s.Id, s.Id, s.Date, s.SaleType, s.TableNumber, s.EmployeeId, s.EmployeeName, s.Status,
                s.TotalAmount, s.AdjustedAmount, s.PaidAmount, s.RefundedAmount, balance,
                s.Status == "COMPLETED" && balance > 0,
                [.. payments[s.Id].OrderBy(p => p.PaidAt).ThenBy(p => p.Id).Select(p => new SalePaymentLine(
                    p.Id, p.PaidAt, p.PaymentMethodId, p.PaymentMethodName, p.Amount, p.Reference,
                    p.UserId, p.UserName, p.CashRegisterSessionId))]);
        })];
    }
}
