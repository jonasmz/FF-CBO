using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Consulta de descuentos, activos e inactivos.
/// </summary>
public sealed class DiscountQueries(IDiscountRepository discounts)
{
    public async Task<Page<DiscountDetails>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await discounts.ListAsync(page, cancellationToken);

        return new Page<DiscountDetails>([.. found.Items.Select(DiscountDetails.From)], found.Total);
    }
}
