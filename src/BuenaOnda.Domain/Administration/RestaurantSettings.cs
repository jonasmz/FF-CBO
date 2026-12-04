using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Administration;

/// <summary>
/// Configuración del restaurante. Existe una sola (RN-03-01).
/// </summary>
public sealed class RestaurantSettings : Entity<short>
{
    public const short SingletonId = 1;
    public const int NameMaxLength = 120;
    public const int AddressMaxLength = 255;
    public const int PhoneMaxLength = 30;
    public const int EmailMaxLength = 320;
    public const int CurrencyCodeLength = 3;
    public const string DefaultName = "Buena Onda";
    public const string DefaultCurrencyCode = "ARS";

    // Para reconstruirla desde la persistencia.
    private RestaurantSettings()
    {
    }

    private RestaurantSettings(DateTimeOffset now)
        : base(SingletonId)
    {
        Name = DefaultName;
        CurrencyCode = DefaultCurrencyCode;
        RequiresReversalApproval = true;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public string Name { get; private set; } = null!;

    public string? Address { get; private set; }

    public string? Phone { get; private set; }

    public string? Email { get; private set; }

    /// <summary>Código de 3 letras en mayúsculas (RN-03-02).</summary>
    public string CurrencyCode { get; private set; } = null!;

    /// <summary>
    /// Si las anulaciones, cortesías y reintegros esperan la aprobación de un ADMIN. Sin ella se confirman al
    /// crearlas.
    /// </summary>
    public bool RequiresReversalApproval { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Configuración con los valores iniciales.</summary>
    public static RestaurantSettings CreateDefault(DateTimeOffset now) => new(now);

    /// <summary>
    /// Reemplaza los datos. Devuelve <c>false</c> si no cambió nada, y en ese caso conserva la fecha de
    /// modificación.
    /// </summary>
    /// <remarks>Los textos se recortan y los opcionales vacíos quedan sin valor.</remarks>
    public Result<bool> Update(
        string name,
        string? address,
        string? phone,
        string? email,
        string currencyCode,
        bool requiresReversalApproval,
        DateTimeOffset now)
    {
        var newName = name?.Trim() ?? string.Empty;
        var newAddress = Optional(address);
        var newPhone = Optional(phone);
        var newEmail = Optional(email);
        var newCurrencyCode = currencyCode?.Trim() ?? string.Empty;

        if (newName.Length is 0 or > NameMaxLength)
        {
            return AdministrationErrors.InvalidRestaurantName;
        }

        if (newAddress?.Length > AddressMaxLength)
        {
            return AdministrationErrors.InvalidAddress;
        }

        if (newPhone?.Length > PhoneMaxLength)
        {
            return AdministrationErrors.InvalidPhone;
        }

        if (newEmail?.Length > EmailMaxLength)
        {
            return AdministrationErrors.InvalidEmail;
        }

        if (newCurrencyCode.Length != CurrencyCodeLength || !newCurrencyCode.All(char.IsAsciiLetter))
        {
            return AdministrationErrors.InvalidCurrencyCode;
        }

        newCurrencyCode = newCurrencyCode.ToUpperInvariant();

        if (newName == Name
            && newAddress == Address
            && newPhone == Phone
            && newEmail == Email
            && newCurrencyCode == CurrencyCode
            && requiresReversalApproval == RequiresReversalApproval)
        {
            return false;
        }

        Name = newName;
        Address = newAddress;
        Phone = newPhone;
        Email = newEmail;
        CurrencyCode = newCurrencyCode;
        RequiresReversalApproval = requiresReversalApproval;
        UpdatedAt = now;
        return true;
    }

    private static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
