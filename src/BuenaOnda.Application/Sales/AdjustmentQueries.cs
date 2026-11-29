using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Consulta de anulaciones y cortesías.
/// </summary>
public sealed class AdjustmentQueries(IAdjustmentRepository adjustments)
{
    public async Task<Page<AdjustmentDetails>> ListAsync(
        AdjustmentStatus? status,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await adjustments.ListAsync(status, page, cancellationToken);

        return new Page<AdjustmentDetails>([.. found.Items.Select(AdjustmentDetails.From)], found.Total);
    }
}
