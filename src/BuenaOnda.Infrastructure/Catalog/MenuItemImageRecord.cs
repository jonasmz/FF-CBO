namespace BuenaOnda.Infrastructure.Catalog;

/// <summary>Fila de <c>menu_item_images</c>: los bytes de la imagen de un producto.</summary>
internal sealed class MenuItemImageRecord
{
    public long MenuItemId { get; set; }

    public string ContentType { get; set; } = null!;

    public byte[] Content { get; set; } = null!;
}
