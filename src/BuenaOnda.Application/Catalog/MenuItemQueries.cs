using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Consulta de productos, se ofrezcan o no.
/// </summary>
public sealed class MenuItemQueries(IMenuItemRepository menuItems)
{
    public async Task<Page<MenuItemDetails>> ListAsync(
        MenuItemFilter filter,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await menuItems.ListAsync(filter, page, cancellationToken);

        return new Page<MenuItemDetails>([.. found.Items.Select(MenuItemDetails.From)], found.Total);
    }

    public async Task<Result<MenuItemDetails>> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        var listing = await menuItems.FindListingAsync(id, cancellationToken);

        return listing is null ? CatalogErrors.MenuItemNotFound : MenuItemDetails.From(listing);
    }
}
