using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Catalog;

/// <summary>
/// Producto del menú. No se elimina: se marca como no disponible (RN-04-09).
/// </summary>
public sealed class MenuItem : Entity<long>
{
    public const int SkuMaxLength = 50;
    public const int NameMaxLength = 120;
    public const int DescriptionMaxLength = 500;

    /// <summary>Mayor precio que admite la persistencia.</summary>
    public const decimal MaxPrice = 9_999_999_999.99m;

    // Para reconstruirlo desde la persistencia.
    private MenuItem()
    {
    }

    /// <summary>Categoría a la que pertenece (RN-04-02).</summary>
    public long CategoryId { get; private set; }

    /// <summary>Código opcional y único (RN-04-04).</summary>
    public string? Sku { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    /// <summary>Mayor o igual que 0 (RN-04-03).</summary>
    public Money Price { get; private set; }

    public bool IsAvailable { get; private set; }

    /// <summary>Cuándo se cargó la imagen ilustrativa; <c>null</c> si no tiene. Sirve de versión de la imagen.</summary>
    public DateTimeOffset? ImageUpdatedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Producto nuevo, disponible. La categoría debe estar activa (RN-04-06).</summary>
    /// <remarks>Los textos se recortan y los opcionales vacíos quedan sin valor.</remarks>
    public static Result<MenuItem> Create(
        Category category,
        string? sku,
        string name,
        string? description,
        decimal price,
        DateTimeOffset now)
    {
        var item = new MenuItem { IsAvailable = true, CreatedAt = now };
        var applied = item.Update(category, sku, name, description, price, now);

        if (applied.IsFailure)
        {
            return applied.Error;
        }

        return item;
    }

    /// <summary>
    /// Reemplaza los datos, sin tocar la disponibilidad. Devuelve <c>false</c> si no cambió nada, y en ese
    /// caso conserva la fecha de modificación.
    /// </summary>
    /// <remarks>
    /// Los textos se recortan y los opcionales vacíos quedan sin valor. No se puede pasar a una categoría
    /// inactiva (RN-04-06); un producto que ya está en una se puede editar.
    /// </remarks>
    public Result<bool> Update(
        Category category,
        string? sku,
        string name,
        string? description,
        decimal price,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(category);

        var newSku = string.IsNullOrWhiteSpace(sku) ? null : sku.Trim();
        var newName = name?.Trim() ?? string.Empty;
        var newDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        if (newSku?.Length > SkuMaxLength)
        {
            return CatalogErrors.InvalidMenuItemSku;
        }

        if (newName.Length is 0 or > NameMaxLength)
        {
            return CatalogErrors.InvalidMenuItemName;
        }

        if (newDescription?.Length > DescriptionMaxLength)
        {
            return CatalogErrors.InvalidMenuItemDescription;
        }

        if (price is < 0 or > MaxPrice)
        {
            return CatalogErrors.InvalidMenuItemPrice;
        }

        if (category.Id != CategoryId && !category.IsActive)
        {
            return CatalogErrors.CategoryInactive;
        }

        var newPrice = Money.From(price);

        if (category.Id == CategoryId
            && newSku == Sku
            && newName == Name
            && newDescription == Description
            && newPrice == Price)
        {
            return false;
        }

        CategoryId = category.Id;
        Sku = newSku;
        Name = newName;
        Description = newDescription;
        Price = newPrice;
        UpdatedAt = now;
        return true;
    }

    /// <summary>Registra que se cargó (o reemplazó) la imagen del producto.</summary>
    public void SetImage(DateTimeOffset now)
    {
        ImageUpdatedAt = now;
        UpdatedAt = now;
    }

    /// <summary>Registra que se quitó la imagen. Devuelve <c>false</c> si no tenía.</summary>
    public bool ClearImage(DateTimeOffset now)
    {
        if (ImageUpdatedAt is null)
        {
            return false;
        }

        ImageUpdatedAt = null;
        UpdatedAt = now;
        return true;
    }

    /// <summary>Cambia la disponibilidad. Devuelve <c>false</c> si ya era la pedida.</summary>
    public bool SetAvailability(bool isAvailable, DateTimeOffset now)
    {
        if (isAvailable == IsAvailable)
        {
            return false;
        }

        IsAvailable = isAvailable;
        UpdatedAt = now;
        return true;
    }

    /// <summary>
    /// Si se ofrece para la venta: está disponible y su categoría activa (RN-04-05 y RN-04-06).
    /// </summary>
    public bool IsOffered(bool categoryIsActive) => IsAvailable && categoryIsActive;
}
