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

internal static class MenuItemImageUrl
{
    /// <summary>URL versionada con la fecha de la imagen: al cambiarla, el navegador la vuelve a pedir.</summary>
    public static string? For(long menuItemId, DateTimeOffset? imageUpdatedAt) =>
        imageUpdatedAt is { } version
            ? $"/api/v1/public/menu-items/{menuItemId}/image?v={version.ToUnixTimeMilliseconds()}"
            : null;
}
