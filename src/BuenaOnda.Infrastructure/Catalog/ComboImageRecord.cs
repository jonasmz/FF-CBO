namespace BuenaOnda.Infrastructure.Catalog;

/// <summary>Fila de <c>combo_images</c>: los bytes de la imagen de un combo.</summary>
internal sealed class ComboImageRecord
{
    public long ComboId { get; set; }

    public string ContentType { get; set; } = null!;

    public byte[] Content { get; set; } = null!;
}
