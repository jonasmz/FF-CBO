using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Catalog;

/// <summary>
/// Mesa del salón. No se elimina: se desactiva (RN-04-09).
/// </summary>
/// <remarks>La ocupación no se guarda: se deduce de las ventas abiertas.</remarks>
public sealed class DiningTable : Entity<long>
{
    public const int NameMaxLength = 80;

    /// <summary>Mayor capacidad que admite la persistencia.</summary>
    public const int MaxCapacity = short.MaxValue;

    // Para reconstruirla desde la persistencia.
    private DiningTable()
    {
    }

    /// <summary>Número positivo y único (RN-04-08).</summary>
    public int TableNumber { get; private set; }

    public string? Name { get; private set; }

    /// <summary>Mayor que 0 (RN-04-08).</summary>
    public short Capacity { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Mesa nueva, activa.</summary>
    /// <remarks>El nombre se recorta y, vacío, queda sin valor.</remarks>
    public static Result<DiningTable> Create(int tableNumber, string? name, int capacity, DateTimeOffset now)
    {
        var table = new DiningTable { CreatedAt = now };
        var applied = table.Update(tableNumber, name, capacity, isActive: true, now);

        if (applied.IsFailure)
        {
            return applied.Error;
        }

        return table;
    }

    /// <summary>
    /// Reemplaza los datos y el estado. Devuelve <c>false</c> si no cambió nada, y en ese caso conserva la
    /// fecha de modificación.
    /// </summary>
    /// <remarks>El nombre se recorta y, vacío, queda sin valor.</remarks>
    public Result<bool> Update(int tableNumber, string? name, int capacity, bool isActive, DateTimeOffset now)
    {
        var newName = string.IsNullOrWhiteSpace(name) ? null : name.Trim();

        if (tableNumber <= 0)
        {
            return CatalogErrors.InvalidTableNumber;
        }

        if (newName?.Length > NameMaxLength)
        {
            return CatalogErrors.InvalidTableName;
        }

        if (capacity is <= 0 or > MaxCapacity)
        {
            return CatalogErrors.InvalidTableCapacity;
        }

        if (tableNumber == TableNumber && newName == Name && capacity == Capacity && isActive == IsActive)
        {
            return false;
        }

        TableNumber = tableNumber;
        Name = newName;
        Capacity = (short)capacity;
        IsActive = isActive;
        UpdatedAt = now;
        return true;
    }
}
