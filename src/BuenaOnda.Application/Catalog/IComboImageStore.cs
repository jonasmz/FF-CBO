namespace BuenaOnda.Application.Catalog;

/// <summary>Almacén de imágenes de combo, dentro de la transacción en curso.</summary>
public interface IComboImageStore
{
    /// <summary>Guarda la imagen del combo, reemplazando la anterior.</summary>
    Task SaveAsync(long comboId, MenuItemImage image, CancellationToken cancellationToken = default);

    Task<MenuItemImage?> FindAsync(long comboId, CancellationToken cancellationToken = default);

    Task DeleteAsync(long comboId, CancellationToken cancellationToken = default);
}
