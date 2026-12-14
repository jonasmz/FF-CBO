using System.Globalization;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Catalog;

/// <summary>Producto de un combo, con su cantidad.</summary>
public sealed record ComboItemDetails(
    long MenuItemId,
    string Name,
    decimal Quantity,
    decimal UnitPrice,
    bool IsOffered);

/// <summary>
/// Datos de un combo, con el precio calculado sobre los precios de lista actuales.
/// </summary>
public sealed record ComboDetails(
    long Id,
    string Name,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    bool IsActive,
    bool IsOffered,
    IReadOnlyList<ComboItemDetails> Items,
    decimal ListPrice,
    decimal DiscountAmount,
    decimal FinalPrice,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version,
    DateTimeOffset? ImageUpdatedAt)
{
    public static ComboDetails From(ComboListing listing)
    {
        ArgumentNullException.ThrowIfNull(listing);

        var combo = listing.Combo;
        var products = listing.Products.ToDictionary(product => product.MenuItemId);
        var price = combo.PriceWith(products.ToDictionary(pair => pair.Key, pair => pair.Value.Price));

        return new ComboDetails(
            combo.Id,
            combo.Name,
            combo.Description,
            combo.DiscountType,
            combo.DiscountValue,
            combo.IsActive,
            listing.IsOffered,
            [
                .. combo.Items.Select(item =>
                {
                    var product = products[item.MenuItemId];
                    return new ComboItemDetails(
                        item.MenuItemId, product.Name, item.Quantity, product.Price.Amount, product.IsOffered);
                }),
            ],
            price.ListPrice.Amount,
            price.DiscountAmount.Amount,
            price.FinalPrice.Amount,
            combo.CreatedAt,
            combo.UpdatedAt,
            combo.Version.ToString(CultureInfo.InvariantCulture),
            combo.ImageUpdatedAt);
    }
}
