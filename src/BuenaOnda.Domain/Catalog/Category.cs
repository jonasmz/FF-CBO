using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Catalog;

/// <summary>
/// Categoría del menú. No se elimina: se desactiva (RN-04-09).
/// </summary>
public sealed class Category : Entity<long>
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 255;

    // Para reconstruirla desde la persistencia.
    private Category()
    {
    }

    /// <summary>Nombre único sin distinguir mayúsculas, sin espacios sobrantes (RN-04-01).</summary>
    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Categoría nueva, activa.</summary>
    /// <remarks>Los textos se recortan y la descripción vacía queda sin valor.</remarks>
    public static Result<Category> Create(string name, string? description, DateTimeOffset now)
    {
        var category = new Category { CreatedAt = now };
        var applied = category.Update(name, description, isActive: true, now);

        if (applied.IsFailure)
        {
            return applied.Error;
        }

        return category;
    }

    /// <summary>
    /// Reemplaza los datos y el estado. Devuelve <c>false</c> si no cambió nada, y en ese caso conserva la
    /// fecha de modificación.
    /// </summary>
    /// <remarks>Los textos se recortan y la descripción vacía queda sin valor.</remarks>
    public Result<bool> Update(string name, string? description, bool isActive, DateTimeOffset now)
    {
        var newName = name?.Trim() ?? string.Empty;
        var newDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        if (newName.Length is 0 or > NameMaxLength)
        {
            return CatalogErrors.InvalidCategoryName;
        }

        if (newDescription?.Length > DescriptionMaxLength)
        {
            return CatalogErrors.InvalidCategoryDescription;
        }

        if (newName == Name && newDescription == Description && isActive == IsActive)
        {
            return false;
        }

        Name = newName;
        Description = newDescription;
        IsActive = isActive;
        UpdatedAt = now;
        return true;
    }
}
