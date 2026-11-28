using System.Globalization;
using BuenaOnda.Domain.Catalog;

namespace BuenaOnda.Application.Catalog;

/// <summary>
/// Datos de una categoría.
/// </summary>
public sealed record CategoryDetails(
    long Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    /// <param name="category">Categoría ya guardada.</param>
    public static CategoryDetails From(Category category) => new(
        category.Id,
        category.Name,
        category.Description,
        category.IsActive,
        category.CreatedAt,
        category.UpdatedAt,
        category.Version.ToString(CultureInfo.InvariantCulture));
}
