namespace BuenaOnda.Domain.Purchasing;

/// <summary>
/// Situación de una orden de compra (RN-06-01).
/// </summary>
public enum PurchaseOrderStatus
{
    /// <summary>En preparación; admite cambios.</summary>
    Draft,

    /// <summary>Pedida al proveedor.</summary>
    Ordered,

    /// <summary>Recibida completa.</summary>
    Received,

    /// <summary>Anulada.</summary>
    Cancelled,
}
