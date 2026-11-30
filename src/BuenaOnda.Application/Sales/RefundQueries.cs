using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Consulta de reintegros.
/// </summary>
public sealed class RefundQueries(IRefundRepository refunds)
{
    public async Task<Page<RefundDetails>> ListAsync(
        RefundStatus? status,
        long? saleId,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await refunds.ListAsync(status, saleId, page, cancellationToken);

        return new Page<RefundDetails>([.. found.Items.Select(RefundDetails.From)], found.Total);
    }

    public async Task<Result<RefundDetails>> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        var refund = await refunds.FindAsync(id, cancellationToken);

        return refund is null ? RefundErrors.NotFound : RefundDetails.From(refund);
    }
}
