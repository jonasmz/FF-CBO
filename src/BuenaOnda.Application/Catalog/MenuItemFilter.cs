namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Filtros del listado de productos; los que no tienen valor no se aplican.
/// </summary>
/// <param name="CategoryId">Categoría de los productos.</param>
/// <param name="Text">Texto contenido en el nombre o en el SKU, sin distinguir mayúsculas.</param>
/// <param name="IsOffered">
/// <c>true</c> para los que se ofrecen (disponibles y de categoría activa); <c>false</c> para el resto.
/// </param>
public sealed record MenuItemFilter(long? CategoryId = null, string? Text = null, bool? IsOffered = null);
