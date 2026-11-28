using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Administration;

/// <summary>
/// Empleado del restaurante. No se elimina: se desactiva (RN-03-04).
/// </summary>
public sealed class Employee : Entity<long>
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 100;
    public const int PhoneMaxLength = 30;

    // Para reconstruirlo desde la persistencia.
    private Employee()
    {
    }

    /// <summary>Código opcional y único (RN-03-03).</summary>
    public string? EmployeeCode { get; private set; }

    public string FirstName { get; private set; } = null!;

    public string LastName { get; private set; } = null!;

    public string? Phone { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Empleado nuevo, activo.</summary>
    /// <remarks>Los textos se recortan y los opcionales vacíos quedan sin valor.</remarks>
    public static Result<Employee> Create(
        string? employeeCode,
        string firstName,
        string lastName,
        string? phone,
        DateTimeOffset now)
    {
        var employee = new Employee { IsActive = true, CreatedAt = now };
        var applied = employee.Update(employeeCode, firstName, lastName, phone, now);

        if (applied.IsFailure)
        {
            return applied.Error;
        }

        return employee;
    }

    /// <summary>
    /// Reemplaza los datos. Devuelve <c>false</c> si no cambió nada, y en ese caso conserva la fecha de
    /// modificación.
    /// </summary>
    /// <remarks>Los textos se recortan y los opcionales vacíos quedan sin valor.</remarks>
    public Result<bool> Update(
        string? employeeCode,
        string firstName,
        string lastName,
        string? phone,
        DateTimeOffset now)
    {
        var newCode = Optional(employeeCode);
        var newFirstName = firstName?.Trim() ?? string.Empty;
        var newLastName = lastName?.Trim() ?? string.Empty;
        var newPhone = Optional(phone);

        if (newCode?.Length > CodeMaxLength)
        {
            return AdministrationErrors.InvalidEmployeeCode;
        }

        if (newFirstName.Length is 0 or > NameMaxLength)
        {
            return AdministrationErrors.InvalidFirstName;
        }

        if (newLastName.Length is 0 or > NameMaxLength)
        {
            return AdministrationErrors.InvalidLastName;
        }

        if (newPhone?.Length > PhoneMaxLength)
        {
            return AdministrationErrors.InvalidEmployeePhone;
        }

        if (newCode == EmployeeCode
            && newFirstName == FirstName
            && newLastName == LastName
            && newPhone == Phone)
        {
            return false;
        }

        EmployeeCode = newCode;
        FirstName = newFirstName;
        LastName = newLastName;
        Phone = newPhone;
        UpdatedAt = now;
        return true;
    }

    /// <summary>Activa al empleado. Devuelve <c>false</c> si ya lo estaba.</summary>
    public bool Activate(DateTimeOffset now) => SetActive(true, now);

    /// <summary>Desactiva al empleado. Devuelve <c>false</c> si ya lo estaba.</summary>
    public bool Deactivate(DateTimeOffset now) => SetActive(false, now);

    private bool SetActive(bool isActive, DateTimeOffset now)
    {
        if (IsActive == isActive)
        {
            return false;
        }

        IsActive = isActive;
        UpdatedAt = now;
        return true;
    }

    private static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
