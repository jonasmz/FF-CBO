using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>Carga y baja de la imagen ilustrativa de un producto.</summary>
public sealed class MenuItemImages(
    IMenuItemRepository menuItems,
    ICategoryRepository categories,
    IMenuItemImageStore store,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public const int MaxBytes = 2 * 1024 * 1024;

    public const string ImageChanged = "menu_items.image_changed";
    public const string ImageRemoved = "menu_items.image_removed";

    /// <summary>Carga o reemplaza la imagen. El tipo se reconoce por el contenido, no por lo declarado.</summary>
    public Task<Result<MenuItemListing>> SetAsync(
        long id,
        byte[] content,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<MenuItemListing>(
            async token =>
            {
                var contentType = Detect(content);

                if (contentType is null)
                {
                    return CatalogErrors.InvalidMenuItemImage;
                }

                var item = await menuItems.FindAsync(id, token);

                if (item is null)
                {
                    return CatalogErrors.MenuItemNotFound;
                }

                await store.SaveAsync(id, new MenuItemImage(contentType, content), token);
                item.SetImage(timeProvider.GetUtcNow());
                audit.Write(CatalogAudit.OnMenuItem(ImageChanged, id));

                return await ListingAsync(item, token);
            },
            cancellationToken);

    public Task<Result<MenuItemListing>> RemoveAsync(long id, CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<MenuItemListing>(
            async token =>
            {
                var item = await menuItems.FindAsync(id, token);

                if (item is null)
                {
                    return CatalogErrors.MenuItemNotFound;
                }

                if (item.ClearImage(timeProvider.GetUtcNow()))
                {
                    await store.DeleteAsync(id, token);
                    audit.Write(CatalogAudit.OnMenuItem(ImageRemoved, id));
                }

                return await ListingAsync(item, token);
            },
            cancellationToken);

    private async Task<MenuItemListing> ListingAsync(MenuItem item, CancellationToken token) =>
        // La clave foránea garantiza que la categoría existe.
        new(item, (await categories.FindAsync(item.CategoryId, token))!.IsActive);

    /// <summary>Tipo de imagen admitido según sus primeros bytes, o <c>null</c>.</summary>
    internal static string? Detect(byte[] content)
    {
        if (content.Length is 0 or > MaxBytes)
        {
            return null;
        }

        if (content.AsSpan().StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }))
        {
            return "image/jpeg";
        }

        if (content.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return "image/png";
        }

        return content.Length > 12
            && content.AsSpan(0, 4).SequenceEqual("RIFF"u8)
            && content.AsSpan(8, 4).SequenceEqual("WEBP"u8)
            ? "image/webp"
            : null;
    }
}
