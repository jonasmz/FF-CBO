namespace BuenaOnda.Application.Catalog;

/// <summary>Imagen ilustrativa de un producto, ya validada.</summary>
public sealed record MenuItemImage(string ContentType, byte[] Content);

/// <summary>Almacén de imágenes de producto, dentro de la transacción en curso.</summary>
public interface IMenuItemImageStore
{
    /// <summary>Guarda la imagen del producto, reemplazando la anterior.</summary>
    Task SaveAsync(long menuItemId, MenuItemImage image, CancellationToken cancellationToken = default);

    Task<MenuItemImage?> FindAsync(long menuItemId, CancellationToken cancellationToken = default);

    Task DeleteAsync(long menuItemId, CancellationToken cancellationToken = default);
}
