using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>Categoría del catálogo público.</summary>
public sealed record PublicCategory(long Id, string Name, string? Description);

/// <summary>Producto del catálogo público: solo lo que ve el cliente.</summary>
public sealed record PublicMenuItem(long Id, long CategoryId, string Name, string? Description, decimal Price, DateTimeOffset? ImageUpdatedAt);

/// <summary>Producto de un combo en el catálogo público.</summary>
public sealed record PublicComboItem(long MenuItemId, string Name, decimal Quantity, DateTimeOffset? ImageUpdatedAt);

/// <summary>Combo que se ofrece, con su precio sobre los precios de lista actuales.</summary>
public sealed record PublicCombo(
    long Id,
    string Name,
    string? Description,
    decimal ListPrice,
    decimal FinalPrice,
    IReadOnlyList<PublicComboItem> Items,
    DateTimeOffset? ImageUpdatedAt);

/// <summary>
/// Catálogo de lectura abierta: solo categorías activas, y productos y combos que se ofrecen. No expone SKU,
/// versiones ni fechas.
/// </summary>
public sealed class PublicMenuQueries(
    IMenuItemRepository menuItems,
    ICategoryRepository categories,
    IMenuItemImageStore images,
    IComboRepository combos,
    IComboImageStore comboImages)
{
    /// <summary>Imagen propia de un combo; <c>null</c> si no tiene.</summary>
    public Task<MenuItemImage?> FindComboImageAsync(long id, CancellationToken cancellationToken = default) =>
        comboImages.FindAsync(id, cancellationToken);

    /// <summary>Todos los combos que se ofrecen, por nombre.</summary>
    public async Task<IReadOnlyList<PublicCombo>> ListCombosAsync(CancellationToken cancellationToken = default)
    {
        var result = new List<PublicCombo>();

        for (var number = 1; ; number++)
        {
            var found = await combos.ListAsync(
                offeredOnly: true, PageRequest.Create(number, PageRequest.MaxPageSize).Value, cancellationToken);
            result.AddRange(found.Items.Select(ToPublic));

            if (found.Items.Count == 0 || number * PageRequest.MaxPageSize >= found.Total)
            {
                return result;
            }
        }
    }

    private static PublicCombo ToPublic(ComboListing listing)
    {
        var details = ComboDetails.From(listing);
        var images = listing.Products.ToDictionary(product => product.MenuItemId, product => product.ImageUpdatedAt);

        return new PublicCombo(
            details.Id,
            details.Name,
            details.Description,
            details.ListPrice,
            details.FinalPrice,
            [.. details.Items.Select(item => new PublicComboItem(item.MenuItemId, item.Name, item.Quantity, images[item.MenuItemId]))],
            details.ImageUpdatedAt);
    }

    public async Task<IReadOnlyList<PublicCategory>> ListCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        var result = new List<PublicCategory>();

        for (var number = 1; ; number++)
        {
            var found = await categories.ListAsync(PageRequest.Create(number, PageRequest.MaxPageSize).Value, cancellationToken);
            result.AddRange(found.Items.Where(category => category.IsActive)
                .Select(category => new PublicCategory(category.Id, category.Name, category.Description)));

            if (found.Items.Count == 0 || number * PageRequest.MaxPageSize >= found.Total)
            {
                return result;
            }
        }
    }

    /// <summary>Imagen de un producto; <c>null</c> si el producto no existe o no tiene.</summary>
    public async Task<MenuItemImage?> FindImageAsync(long id, CancellationToken cancellationToken = default)
    {
        var listing = await menuItems.FindListingAsync(id, cancellationToken);

        return listing?.Item.ImageUpdatedAt is not null
            ? await images.FindAsync(id, cancellationToken)
            : null;
    }

    public async Task<Page<PublicMenuItem>> ListItemsAsync(
        long? categoryId,
        string? search,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await menuItems.ListAsync(new MenuItemFilter(categoryId, search, IsOffered: true), page, cancellationToken);

        return new Page<PublicMenuItem>(
            [.. found.Items.Select(MenuItemDetails.From)
                .Select(item => new PublicMenuItem(item.Id, item.CategoryId, item.Name, item.Description, item.Price, item.ImageUpdatedAt))],
            found.Total);
    }
}
