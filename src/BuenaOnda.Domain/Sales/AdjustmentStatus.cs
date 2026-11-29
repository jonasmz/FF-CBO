namespace BuenaOnda.Domain.Sales;

/// <summary>Estado de un ajuste. Confirmado y cancelado son finales (RN-09-01).</summary>
public enum AdjustmentStatus
{
    Pending,
    Confirmed,
    Cancelled,
}
