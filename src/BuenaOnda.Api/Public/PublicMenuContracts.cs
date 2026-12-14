using BuenaOnda.Application.Catalog;

namespace BuenaOnda.Api.Public;

/// <summary>Producto del catálogo público. <c>imageUrl</c> es nulo si no tiene imagen.</summary>
public sealed record PublicMenuItemResponse(
    long Id,
    long CategoryId,
    string Name,
    string? Description,
    decimal Price,
    string? ImageUrl)
{
    internal static PublicMenuItemResponse From(PublicMenuItem item) => new(
        item.Id, item.CategoryId, item.Name, item.Description, item.Price,
        MenuItemImageUrl.For(item.Id, item.ImageUpdatedAt));
}

/// <summary>Producto de un combo del catálogo público.</summary>
public sealed record PublicComboItemResponse(string Name, decimal Quantity, string? ImageUrl);

/// <summary>Combo que se ofrece: <c>finalPrice</c> es <c>listPrice</c> menos su descuento.</summary>
public sealed record PublicComboResponse(
    long Id,
    string Name,
    string? Description,
    decimal ListPrice,
    decimal FinalPrice,
    IReadOnlyList<PublicComboItemResponse> Items,
    string? ImageUrl)
{
    internal static PublicComboResponse From(PublicCombo combo) => new(
        combo.Id, combo.Name, combo.Description, combo.ListPrice, combo.FinalPrice,
        [.. combo.Items.Select(item => new PublicComboItemResponse(
            item.Name, item.Quantity, MenuItemImageUrl.For(item.MenuItemId, item.ImageUpdatedAt)))],
        ComboImageUrl.For(combo.Id, combo.ImageUpdatedAt));
}

internal static class ComboImageUrl
{
    /// <summary>URL versionada, como la de los productos.</summary>
    public static string? For(long comboId, DateTimeOffset? imageUpdatedAt) =>
        imageUpdatedAt is { } version
            ? $"/api/v1/public/combos/{comboId}/image?v={version.ToUnixTimeMilliseconds()}"
            : null;
}

internal static class MenuItemImageUrl
{
    /// <summary>URL versionada con la fecha de la imagen: al cambiarla, el navegador la vuelve a pedir.</summary>
    public static string? For(long menuItemId, DateTimeOffset? imageUpdatedAt) =>
        imageUpdatedAt is { } version
            ? $"/api/v1/public/menu-items/{menuItemId}/image?v={version.ToUnixTimeMilliseconds()}"
            : null;
}
