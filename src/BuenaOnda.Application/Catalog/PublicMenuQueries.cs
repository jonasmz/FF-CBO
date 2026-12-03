using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>Categoría del catálogo público.</summary>
public sealed record PublicCategory(long Id, string Name, string? Description);

/// <summary>Producto del catálogo público: solo lo que ve el cliente.</summary>
public sealed record PublicMenuItem(long Id, long CategoryId, string Name, string? Description, decimal Price);

/// <summary>
/// Catálogo de lectura abierta: solo categorías activas y productos que se ofrecen. No expone SKU,
/// versiones ni fechas.
/// </summary>
public sealed class PublicMenuQueries(IMenuItemRepository menuItems, ICategoryRepository categories)
{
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

    public async Task<Page<PublicMenuItem>> ListItemsAsync(
        long? categoryId,
        string? search,
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await menuItems.ListAsync(new MenuItemFilter(categoryId, search, IsOffered: true), page, cancellationToken);

        return new Page<PublicMenuItem>(
            [.. found.Items.Select(MenuItemDetails.From)
                .Select(item => new PublicMenuItem(item.Id, item.CategoryId, item.Name, item.Description, item.Price))],
            found.Total);
    }
}
