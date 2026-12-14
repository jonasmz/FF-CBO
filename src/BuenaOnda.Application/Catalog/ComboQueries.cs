using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Consulta de combos, con su precio sobre los precios de lista actuales.
/// </summary>
public sealed class ComboQueries(IComboRepository combos)
{
    public async Task<Page<ComboDetails>> ListAsync(
        bool offeredOnly,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await combos.ListAsync(offeredOnly, page, cancellationToken);

        return new Page<ComboDetails>([.. found.Items.Select(ComboDetails.From)], found.Total);
    }

    public async Task<Result<ComboDetails>> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        var listing = await combos.FindListingAsync(id, cancellationToken);

        return listing is null ? CatalogErrors.ComboNotFound : ComboDetails.From(listing);
    }
}
