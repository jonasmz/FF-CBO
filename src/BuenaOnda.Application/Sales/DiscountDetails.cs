using System.Globalization;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Datos de un descuento.
/// </summary>
public sealed record DiscountDetails(
    long Id,
    string Name,
    DiscountType DiscountType,
    decimal Value,
    DateOnly? StartDate,
    DateOnly? EndDate,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    /// <param name="discount">Descuento ya guardado.</param>
    public static DiscountDetails From(Discount discount) => new(
        discount.Id,
        discount.Name,
        discount.DiscountType,
        discount.Value,
        discount.StartDate,
        discount.EndDate,
        discount.IsActive,
        discount.CreatedAt,
        discount.UpdatedAt,
        discount.Version.ToString(CultureInfo.InvariantCulture));
}
