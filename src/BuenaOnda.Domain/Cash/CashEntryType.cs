namespace BuenaOnda.Domain.Cash;

/// <summary>
/// Origen de un asiento de caja.
/// </summary>
public enum CashEntryType
{
    /// <summary>Ingreso manual de efectivo.</summary>
    CashIn,

    /// <summary>Egreso manual de efectivo.</summary>
    CashOut,
}
