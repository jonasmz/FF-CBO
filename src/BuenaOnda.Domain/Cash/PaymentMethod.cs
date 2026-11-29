using BuenaOnda.Domain.Common;

namespace BuenaOnda.Domain.Cash;

/// <summary>
/// Medio de pago. No se elimina: se desactiva.
/// </summary>
public sealed class PaymentMethod : Entity<long>
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 80;

    /// <summary>Código del medio inicial en efectivo.</summary>
    public const string CashCode = "CASH";

    // Para reconstruirlo desde la persistencia.
    private PaymentMethod()
    {
    }

    /// <summary>Código único, en mayúsculas y sin espacios sobrantes (RN-07-08).</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Nombre único, sin espacios sobrantes (RN-07-08).</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Si sus cobros y devoluciones mueven el efectivo de la caja.</summary>
    public bool AffectsCashBalance { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Versión de fila para la concurrencia optimista. La asigna la persistencia.</summary>
    public uint Version { get; private set; }

    /// <summary>Medio de pago nuevo, activo.</summary>
    /// <remarks>Los textos se recortan y el código pasa a mayúsculas.</remarks>
    public static Result<PaymentMethod> Create(
        string code,
        string name,
        bool affectsCashBalance,
        DateTimeOffset now)
    {
        var method = new PaymentMethod { CreatedAt = now };
        var applied = method.Update(
            code, name, affectsCashBalance, isActive: true, isUsed: false, now);

        if (applied.IsFailure)
        {
            return applied.Error;
        }

        return method;
    }

    /// <summary>Medios con los que empieza el restaurante.</summary>
    public static IReadOnlyList<PaymentMethod> CreateDefaults(DateTimeOffset now) =>
    [
        Create(CashCode, "Efectivo", affectsCashBalance: true, now).Value,
        Create("DEBIT_CARD", "Tarjeta de débito", affectsCashBalance: false, now).Value,
        Create("CREDIT_CARD", "Tarjeta de crédito", affectsCashBalance: false, now).Value,
        Create("BANK_TRANSFER", "Transferencia bancaria", affectsCashBalance: false, now).Value,
    ];

    /// <summary>
    /// Reemplaza los datos y el estado. Devuelve <c>false</c> si no cambió nada, y en ese caso conserva la
    /// fecha de modificación.
    /// </summary>
    /// <remarks>Los textos se recortan y el código pasa a mayúsculas.</remarks>
    /// <param name="code">Código.</param>
    /// <param name="name">Nombre.</param>
    /// <param name="affectsCashBalance">Si mueve el efectivo.</param>
    /// <param name="isActive">Estado.</param>
    /// <param name="isUsed">
    /// Si ya se usó en alguna operación: entonces <paramref name="affectsCashBalance"/> no cambia (RN-07-09).
    /// </param>
    /// <param name="now">Fecha del cambio.</param>
    public Result<bool> Update(
        string code,
        string name,
        bool affectsCashBalance,
        bool isActive,
        bool isUsed,
        DateTimeOffset now)
    {
        var newCode = code?.Trim().ToUpperInvariant() ?? string.Empty;
        var newName = name?.Trim() ?? string.Empty;

        if (newCode.Length is 0 or > CodeMaxLength)
        {
            return CashErrors.InvalidPaymentMethodCode;
        }

        if (newName.Length is 0 or > NameMaxLength)
        {
            return CashErrors.InvalidPaymentMethodName;
        }

        if (isUsed && affectsCashBalance != AffectsCashBalance)
        {
            return CashErrors.PaymentMethodBalanceLocked;
        }

        if (newCode == Code
            && newName == Name
            && affectsCashBalance == AffectsCashBalance
            && isActive == IsActive)
        {
            return false;
        }

        Code = newCode;
        Name = newName;
        AffectsCashBalance = affectsCashBalance;
        IsActive = isActive;
        UpdatedAt = now;
        return true;
    }
}
