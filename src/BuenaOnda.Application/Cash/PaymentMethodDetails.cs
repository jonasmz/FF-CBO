using System.Globalization;
using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Datos de un medio de pago.
/// </summary>
public sealed record PaymentMethodDetails(
    long Id,
    string Code,
    string Name,
    bool AffectsCashBalance,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Version)
{
    /// <param name="method">Medio de pago ya guardado.</param>
    public static PaymentMethodDetails From(PaymentMethod method) => new(
        method.Id,
        method.Code,
        method.Name,
        method.AffectsCashBalance,
        method.IsActive,
        method.CreatedAt,
        method.UpdatedAt,
        method.Version.ToString(CultureInfo.InvariantCulture));
}
