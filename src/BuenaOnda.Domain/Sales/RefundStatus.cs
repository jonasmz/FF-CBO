namespace BuenaOnda.Domain.Sales;

public enum RefundStatus
{
    Pending,
    Confirmed,

    /// <summary>Estado final: la solicitud no se confirmó.</summary>
    Cancelled,
}
