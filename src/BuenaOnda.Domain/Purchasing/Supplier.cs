using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Purchasing;

/// <summary>
/// Proveedor de insumos. No se elimina: se desactiva.
/// </summary>
public sealed class Supplier : Entity<long>
{
    public const int NameMaxLength = 120;
    public const int ContactNameMaxLength = 120;
    public const int PhoneMaxLength = 30;
    public const int EmailMaxLength = 320;
    public const int AddressMaxLength = 255;

    // Para reconstruirlo desde la persistencia.
    private Supplier()
    {
    }

    public string Name { get; private set; } = null!;

    public string? ContactName { get; private set; }

    public string? Phone { get; private set; }

    public string? Email { get; private set; }

    public string? Address { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Proveedor nuevo, activo.</summary>
    /// <remarks>Los textos se recortan y los opcionales vacíos quedan sin valor.</remarks>
    public static Result<Supplier> Create(
        string name,
        string? contactName,
        string? phone,
        string? email,
        string? address,
        DateTimeOffset now)
    {
        var supplier = new Supplier { CreatedAt = now };
        var applied = supplier.Update(name, contactName, phone, email, address, isActive: true, now);

        if (applied.IsFailure)
        {
            return applied.Error;
        }

        return supplier;
    }

    /// <summary>
    /// Reemplaza los datos y el estado. Devuelve <c>false</c> si no cambió nada, y en ese caso conserva la
    /// fecha de modificación.
    /// </summary>
    /// <remarks>Los textos se recortan y los opcionales vacíos quedan sin valor.</remarks>
    public Result<bool> Update(
        string name,
        string? contactName,
        string? phone,
        string? email,
        string? address,
        bool isActive,
        DateTimeOffset now)
    {
        var newName = name?.Trim() ?? string.Empty;
        var newContactName = Optional(contactName);
        var newPhone = Optional(phone);
        var newEmail = Optional(email);
        var newAddress = Optional(address);

        if (newName.Length is 0 or > NameMaxLength)
        {
            return PurchasingErrors.InvalidSupplierName;
        }

        if (newContactName?.Length > ContactNameMaxLength)
        {
            return PurchasingErrors.InvalidContactName;
        }

        if (newPhone?.Length > PhoneMaxLength)
        {
            return PurchasingErrors.InvalidSupplierPhone;
        }

        if (newEmail?.Length > EmailMaxLength)
        {
            return PurchasingErrors.InvalidSupplierEmail;
        }

        if (newAddress?.Length > AddressMaxLength)
        {
            return PurchasingErrors.InvalidSupplierAddress;
        }

        if (newName == Name
            && newContactName == ContactName
            && newPhone == Phone
            && newEmail == Email
            && newAddress == Address
            && isActive == IsActive)
        {
            return false;
        }

        Name = newName;
        ContactName = newContactName;
        Phone = newPhone;
        Email = newEmail;
        Address = newAddress;
        IsActive = isActive;
        UpdatedAt = now;
        return true;
    }

    private static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
