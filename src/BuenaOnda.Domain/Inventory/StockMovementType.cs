namespace BuenaOnda.Domain.Inventory;

/// <summary>
/// Motivo de un cambio de stock.
/// </summary>
public enum StockMovementType
{
    /// <summary>Entrada por compra.</summary>
    Purchase,

    /// <summary>Consumo por venta.</summary>
    Sale,

    /// <summary>Merma.</summary>
    Waste,

    /// <summary>Corrección manual, en cualquier sentido.</summary>
    Adjustment,

    /// <summary>Reposición por anulación o reintegro.</summary>
    Return,
}
