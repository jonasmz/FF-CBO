using System.Globalization;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Datos de un producto.
/// </summary>
public sealed record MenuItemDetails(
    long Id,
    long CategoryId,
    string? Sku,
    string Name,
    string? Description,
    decimal Price,
    bool IsAvailable,
    bool IsOffered,
    DateTimeOffset? ImageUpdatedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    /// <param name="listing">Producto ya guardado.</param>
    public static MenuItemDetails From(MenuItemListing listing)
    {
        var (item, categoryIsActive) = listing;

        return new MenuItemDetails(
            item.Id,
            item.CategoryId,
            item.Sku,
            item.Name,
            item.Description,
            item.Price.Amount,
            item.IsAvailable,
            item.IsOffered(categoryIsActive),
            item.ImageUpdatedAt,
            item.CreatedAt,
            item.UpdatedAt,
            item.Version.ToString(CultureInfo.InvariantCulture));
    }
}
