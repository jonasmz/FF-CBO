using System.Globalization;
using BuenaOnda.Domain.Purchasing;

namespace BuenaOnda.Application.Purchasing;

/// <summary>
/// Datos de un proveedor.
/// </summary>
public sealed record SupplierDetails(
    long Id,
    string Name,
    string? ContactName,
    string? Phone,
    string? Email,
    string? Address,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    /// <param name="supplier">Proveedor ya guardado.</param>
    public static SupplierDetails From(Supplier supplier) => new(
        supplier.Id,
        supplier.Name,
        supplier.ContactName,
        supplier.Phone,
        supplier.Email,
        supplier.Address,
        supplier.IsActive,
        supplier.CreatedAt,
        supplier.UpdatedAt,
        supplier.Version.ToString(CultureInfo.InvariantCulture));
}
