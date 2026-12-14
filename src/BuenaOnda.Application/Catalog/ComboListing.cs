using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Catalog;

/// <summary>Producto de un combo con sus datos actuales.</summary>
/// <param name="IsOffered">Si el producto se ofrece (RN-08-04).</param>
public sealed record ComboProductListing(
    long MenuItemId, string Name, Money Price, bool IsOffered, DateTimeOffset? ImageUpdatedAt = null);

/// <summary>Combo con los datos actuales de sus productos.</summary>
public sealed record ComboListing(Combo Combo, IReadOnlyList<ComboProductListing> Products)
{
    /// <summary>Si se ofrece: está activo y se ofrecen todos sus productos (RN-10-05).</summary>
    public bool IsOffered => Combo.IsActive && Products.All(product => product.IsOffered);
}
