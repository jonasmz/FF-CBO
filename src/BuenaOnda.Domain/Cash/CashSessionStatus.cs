namespace BuenaOnda.Domain.Cash;

/// <summary>
/// Situación de una sesión de caja.
/// </summary>
public enum CashSessionStatus
{
    /// <summary>Abierta: admite operaciones.</summary>
    Open,

    /// <summary>Cerrada con su arqueo; no se reabre (RN-07-03).</summary>
    Closed,
}
