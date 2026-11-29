namespace BuenaOnda.Domain.Sales;

/// <summary>Estado de una venta. Solo abierta admite cambios (RN-08-09).</summary>
public enum SaleStatus
{
    Open,
    Completed,
    Cancelled,
}
