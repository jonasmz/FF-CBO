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

    /// <summary>Anulación de un producto vendido. No participa del efectivo esperado.</summary>
    ProductVoid,

    /// <summary>Cortesía. No participa del efectivo esperado.</summary>
    Courtesy,

    /// <summary>
    /// Reintegro. El efectivo esperado no sale del asiento sino de sus devoluciones.
    /// </summary>
    Refund,
}
