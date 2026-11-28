using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Consulta de mesas, activas e inactivas.
/// </summary>
public sealed class DiningTableQueries(IDiningTableRepository tables)
{
    public async Task<Page<DiningTableDetails>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await tables.ListAsync(page, cancellationToken);

        return new Page<DiningTableDetails>([.. found.Items.Select(DiningTableDetails.From)], found.Total);
    }
}
