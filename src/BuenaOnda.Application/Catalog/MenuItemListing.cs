using BuenaOnda.Domain.Catalog;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Producto junto con el estado de su categoría, que decide si se ofrece.
/// </summary>
public sealed record MenuItemListing(MenuItem Item, bool CategoryIsActive);
