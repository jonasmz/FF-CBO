namespace BuenaOnda.Domain.Cash;

/// <summary>
/// Origen de un asiento de caja.
/// </summary>
public enum CashEntryType
{
    /// <summary>Venta completada. No participa del efectivo esperado, que sale de los cobros.</summary>
    Sale,

    /// <summary>Ingreso manual de efectivo.</summary>
    CashIn,

    /// <summary>Egreso manual de efectivo.</summary>
    CashOut,
}
